import Foundation
import Combine
import Security

@MainActor
final class AccountService: ObservableObject {
    @Published private(set) var isAuthenticated = false
    @Published private(set) var isCheckingSession = true
    @Published private(set) var email = ""
    @Published private(set) var userID = ""
    @Published private(set) var idToken = ""
    @Published private(set) var username = ""
    @Published private(set) var shortPlayerID = ""
    @Published private(set) var hasUsername = false
    @Published private(set) var isCheckingProfile = false
    @Published private(set) var profileError = ""

    // Public short ID is persisted in Firestore; Firebase Auth UID remains unchanged.
    var playerID: String { shortPlayerID }

    private let keychainService = "com.nexusstrike.game.auth"
    private let refreshTokenKey = "firebase.refreshToken"
    private let userIDKey = "firebase.userID"

    private var apiKey: String {
        Bundle.main.object(forInfoDictionaryKey: "NEXUS_FIREBASE_API_KEY") as? String ?? ""
    }

    private var projectID: String {
        Bundle.main.object(forInfoDictionaryKey: "NEXUS_FIREBASE_PROJECT_ID") as? String ?? ""
    }

    private var documentsRoot: String {
        "https://firestore.googleapis.com/v1/projects/\(projectID)/databases/(default)/documents"
    }

    // Firestore Write.update.name must be a resource name, not an HTTPS URL.
    private var documentResourceRoot: String {
        "projects/\(projectID)/databases/(default)/documents"
    }

    struct AuthResponse: Decodable {
        let idToken: String
        let email: String
        let refreshToken: String
        let localId: String
    }

    struct RefreshResponse: Decodable {
        let id_token: String
        let refresh_token: String
        let user_id: String
        let user_email: String?
    }

    func createAccount(email: String, password: String) async throws {
        try await authenticate(endpoint: "accounts:signUp", email: email, password: password)
    }

    func signIn(email: String, password: String) async throws {
        try await authenticate(endpoint: "accounts:signInWithPassword", email: email, password: password)
    }

    func signOut() {
        deleteRefreshToken()
        deleteUserID()
        isAuthenticated = false
        email = ""
        userID = ""
        idToken = ""
        username = ""
        shortPlayerID = ""
        hasUsername = false
        profileError = ""
        isCheckingProfile = false
    }

    private func authenticate(endpoint: String, email: String, password: String) async throws {
        try validateAuthConfiguration()
        guard let url = URL(string: "https://identitytoolkit.googleapis.com/v1/\(endpoint)?key=\(apiKey)") else {
            throw AccountError.message("Não foi possível preparar a conexão segura.")
        }

        var request = URLRequest(url: url)
        request.httpMethod = "POST"
        request.setValue("application/json", forHTTPHeaderField: "Content-Type")
        request.httpBody = try JSONSerialization.data(withJSONObject: [
            "email": email,
            "password": password,
            "returnSecureToken": true
        ])

        let data = try await perform(request)
        let response = try JSONDecoder().decode(AuthResponse.self, from: data)
        saveRefreshToken(response.refreshToken)
        saveUserID(response.localId)
        self.email = response.email
        self.userID = response.localId
        self.idToken = response.idToken
        username = ""
        shortPlayerID = ""
        hasUsername = false
        profileError = ""
        isAuthenticated = true
        await loadPlayerProfile()
    }

    func restoreSession() async {
        defer { isCheckingSession = false }
        guard let refreshToken = loadRefreshToken(), !refreshToken.isEmpty else { return }

        do {
            try validateAuthConfiguration()
            guard let url = URL(string: "https://securetoken.googleapis.com/v1/token?key=\(apiKey)") else { return }
            var request = URLRequest(url: url)
            request.httpMethod = "POST"
            request.setValue("application/x-www-form-urlencoded", forHTTPHeaderField: "Content-Type")
            var components = URLComponents()
            components.queryItems = [
                URLQueryItem(name: "grant_type", value: "refresh_token"),
                URLQueryItem(name: "refresh_token", value: refreshToken)
            ]
            request.httpBody = components.percentEncodedQuery?.data(using: .utf8)

            let data = try await perform(request)
            let response = try JSONDecoder().decode(RefreshResponse.self, from: data)
            saveRefreshToken(response.refresh_token)
            saveUserID(response.user_id)
            email = response.user_email ?? ""
            userID = response.user_id
            idToken = response.id_token
            isAuthenticated = true
            await loadPlayerProfile()
        } catch {
            // Preserve the refresh token on transient network/configuration errors.
            isAuthenticated = false
            email = ""
            userID = ""
            idToken = ""
        }
    }

    func loadPlayerProfile() async {
        guard isAuthenticated, !idToken.isEmpty, !userID.isEmpty else { return }
        isCheckingProfile = true
        profileError = ""
        defer { isCheckingProfile = false }

        do {
            let path = "\(documentsRoot)/users/\(userID)"
            var request = URLRequest(url: URL(string: path)!)
            request.httpMethod = "GET"
            request.setValue("Bearer \(idToken)", forHTTPHeaderField: "Authorization")
            let (data, status) = try await firestoreRequest(request)
            if status == 404 {
                username = ""
                hasUsername = false
                return
            }
            guard (200...299).contains(status) else {
                throw AccountError.message(firestoreMessage(from: data, status: status))
            }
            let object = (try? JSONSerialization.jsonObject(with: data)) as? [String: Any]
            let fields = object?["fields"] as? [String: Any]
            let usernameField = fields?["username"] as? [String: Any]
            let loadedName = usernameField?["stringValue"] as? String ?? ""
            username = loadedName
            hasUsername = !loadedName.isEmpty
            let storedCode = (fields?["playerID"] as? [String: Any])?["stringValue"] as? String ?? ""
            if hasUsername {
                if storedCode.isEmpty {
                    try await reserveShortPlayerID()
                } else {
                    shortPlayerID = "NS-\(storedCode)"
                }
            }
        } catch {
            profileError = error.localizedDescription
        }
    }

    func checkUsernameAvailability(_ proposed: String) async throws -> Bool {
        let (displayName, key) = try validatedUsername(proposed)
        _ = displayName
        let path = "\(documentsRoot)/usernames/\(key)"
        var request = URLRequest(url: URL(string: path)!)
        request.httpMethod = "GET"
        request.setValue("Bearer \(idToken)", forHTTPHeaderField: "Authorization")
        let (data, status) = try await firestoreRequest(request)
        if status == 404 { return true }
        if (200...299).contains(status) { return false }
        throw AccountError.message(firestoreMessage(from: data, status: status))
    }

    struct PlayerLookup {
        let userID: String
        let username: String
        let playerID: String
    }

    // Supports future friend search by either public name or permanent player ID.
    func findPlayer(_ query: String) async throws -> PlayerLookup? {
        let value = query.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !value.isEmpty else { return nil }

        let isPlayerID = value.uppercased().hasPrefix("NS-")
        let lookupPath: String
        if isPlayerID {
            let code = String(value.dropFirst(3)).uppercased()
            guard code.count == 8 else { return nil }
            lookupPath = "\(documentsRoot)/playerIDs/\(code)"
        } else {
            let (_, key) = try validatedUsername(value)
            lookupPath = "\(documentsRoot)/usernames/\(key)"
        }

        var lookupRequest = URLRequest(url: URL(string: lookupPath)!)
        lookupRequest.httpMethod = "GET"
        lookupRequest.setValue("Bearer \(idToken)", forHTTPHeaderField: "Authorization")
        let (lookupData, lookupStatus) = try await firestoreRequest(lookupRequest)
        if lookupStatus == 404 { return nil }
        guard (200...299).contains(lookupStatus) else {
            throw AccountError.message(firestoreMessage(from: lookupData, status: lookupStatus))
        }

        let lookupObject = (try? JSONSerialization.jsonObject(with: lookupData)) as? [String: Any]
        let lookupFields = lookupObject?["fields"] as? [String: Any]
        let foundUID = (lookupFields?["uid"] as? [String: Any])?["stringValue"] as? String ?? ""
        guard !foundUID.isEmpty else { return nil }

        let userPath = "\(documentsRoot)/users/\(foundUID)"
        var userRequest = URLRequest(url: URL(string: userPath)!)
        userRequest.httpMethod = "GET"
        userRequest.setValue("Bearer \(idToken)", forHTTPHeaderField: "Authorization")
        let (userData, userStatus) = try await firestoreRequest(userRequest)
        if userStatus == 404 { return nil }
        guard (200...299).contains(userStatus) else {
            throw AccountError.message(firestoreMessage(from: userData, status: userStatus))
        }

        let userObject = (try? JSONSerialization.jsonObject(with: userData)) as? [String: Any]
        let userFields = userObject?["fields"] as? [String: Any]
        let foundName = (userFields?["username"] as? [String: Any])?["stringValue"] as? String ?? ""
        let storedCode = (userFields?["playerID"] as? [String: Any])?["stringValue"] as? String ?? ""
        guard !foundName.isEmpty, !storedCode.isEmpty else { return nil }
        return PlayerLookup(userID: foundUID, username: foundName, playerID: "NS-\(storedCode)")
    }

    func claimUsername(_ proposed: String) async throws {
        guard isAuthenticated, !idToken.isEmpty, !userID.isEmpty else {
            throw AccountError.message("Entre na sua conta antes de escolher o nome.")
        }
        guard !hasUsername else {
            throw AccountError.message("Esta conta já possui um nome de jogador.")
        }
        try validateFirestoreConfiguration()
        let (displayName, key) = try validatedUsername(proposed)

        let code = try generateShortPlayerID()
        let usernameDocument = "\(documentResourceRoot)/usernames/\(key)"
        let userDocument = "\(documentResourceRoot)/users/\(userID)"
        let playerIDDocument = "\(documentResourceRoot)/playerIDs/\(code)"
        let writes: [[String: Any]] = [
            [
                "update": [
                    "name": usernameDocument,
                    "fields": [
                        "uid": ["stringValue": userID],
                        "username": ["stringValue": displayName],
                        "usernameKey": ["stringValue": key]
                    ]
                ],
                "currentDocument": ["exists": false]
            ],
            [
                "update": [
                    "name": userDocument,
                    "fields": [
                        "username": ["stringValue": displayName],
                        "usernameKey": ["stringValue": key],
                        "playerID": ["stringValue": code]
                    ]
                ]
            ],
            [
                "update": [
                    "name": playerIDDocument,
                    "fields": ["uid": ["stringValue": userID]]
                ],
                "currentDocument": ["exists": false]
            ]
        ]

        guard let url = URL(string: "\(documentsRoot):commit") else {
            throw AccountError.message("Não foi possível preparar o cadastro do nome.")
        }
        var request = URLRequest(url: url)
        request.httpMethod = "POST"
        request.setValue("application/json", forHTTPHeaderField: "Content-Type")
        request.setValue("Bearer \(idToken)", forHTTPHeaderField: "Authorization")
        request.httpBody = try JSONSerialization.data(withJSONObject: ["writes": writes])

        let (data, status) = try await firestoreRequest(request)
        guard (200...299).contains(status) else {
            let details = firestoreErrorDetails(from: data)
            if details.contains("ALREADY_EXISTS") || details.contains("FAILED_PRECONDITION") ||
                details.localizedCaseInsensitiveContains("already exists") {
                throw AccountError.message("Usuário existente. Escolha outro nome.")
            }
            throw AccountError.message(firestoreMessage(from: data, status: status))
        }

        username = displayName
        shortPlayerID = "NS-\(code)"
        hasUsername = true
        profileError = ""
    }

    private func reserveShortPlayerID() async throws {
        let code = try generateShortPlayerID()
        let userDocument = "\(documentsRoot)/users/\(userID)"
        let playerDocument = "\(documentResourceRoot)/playerIDs/\(code)"
        let writes: [[String: Any]] = [
            [
                "update": [
                    "name": userDocument,
                    "fields": ["playerID": ["stringValue": code]]
                ]
            ],
            [
                "update": [
                    "name": playerDocument,
                    "fields": ["uid": ["stringValue": userID]]
                ],
                "currentDocument": ["exists": false]
            ]
        ]
        guard let url = URL(string: "\(documentsRoot):commit") else {
            throw AccountError.message("Não foi possível gerar seu ID de jogador.")
        }
        var request = URLRequest(url: url)
        request.httpMethod = "POST"
        request.setValue("application/json", forHTTPHeaderField: "Content-Type")
        request.setValue("Bearer \(idToken)", forHTTPHeaderField: "Authorization")
        request.httpBody = try JSONSerialization.data(withJSONObject: ["writes": writes])
        let (data, status) = try await firestoreRequest(request)
        guard (200...299).contains(status) else {
            throw AccountError.message(firestoreMessage(from: data, status: status))
        }
        shortPlayerID = "NS-\(code)"
    }

    private func generateShortPlayerID() throws -> String {
        let alphabet = Array("ABCDEFGHJKLMNPQRSTUVWXYZ23456789")
        var bytes = [UInt8](repeating: 0, count: 8)
        let status = SecRandomCopyBytes(kSecRandomDefault, bytes.count, &bytes)
        guard status == errSecSuccess else {
            throw AccountError.message("Não foi possível gerar um ID seguro.")
        }
        return String(bytes.map { alphabet[Int($0) % alphabet.count] })
    }

    private func validatedUsername(_ proposed: String) throws -> (String, String) {
        let display = proposed.trimmingCharacters(in: .whitespacesAndNewlines)
        let key = display.lowercased()
        let allowed = CharacterSet(charactersIn: "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_")
        guard display.count >= 3, display.count <= 16,
              display.unicodeScalars.allSatisfy({ allowed.contains($0) }) else {
            throw AccountError.message("Use de 3 a 16 caracteres: letras sem acento, números ou sublinhado (_).")
        }
        return (display, key)
    }

    private func validateAuthConfiguration() throws {
        if apiKey.isEmpty || apiKey == "CONFIGURE_FIREBASE_API_KEY" {
            throw AccountError.message("A autenticação online ainda precisa ser configurada no Firebase.")
        }
    }

    private func validateFirestoreConfiguration() throws {
        if projectID.isEmpty || projectID == "CONFIGURE_FIREBASE_PROJECT_ID" {
            throw AccountError.message("O ID do projeto Firestore não foi configurado no app.")
        }
    }

    private func perform(_ request: URLRequest) async throws -> Data {
        let (data, response) = try await URLSession.shared.data(for: request)
        guard let http = response as? HTTPURLResponse else {
            throw AccountError.message("Resposta inválida do servidor. Tente novamente.")
        }
        guard (200...299).contains(http.statusCode) else {
            let firebaseError = (try? JSONDecoder().decode(FirebaseErrorEnvelope.self, from: data))?.error.message ?? ""
            throw AccountError.message(Self.friendlyMessage(for: firebaseError))
        }
        return data
    }

    private func firestoreRequest(_ request: URLRequest) async throws -> (Data, Int) {
        try validateFirestoreConfiguration()
        let (data, response) = try await URLSession.shared.data(for: request)
        guard let http = response as? HTTPURLResponse else {
            throw AccountError.message("Resposta inválida do Firestore. Tente novamente.")
        }
        return (data, http.statusCode)
    }

    private func firestoreErrorDetails(from data: Data) -> String {
        let object = (try? JSONSerialization.jsonObject(with: data)) as? [String: Any]
        let error = object?["error"] as? [String: Any]
        return "\(error?["status"] ?? "") \(error?["message"] ?? "")"
    }

    private func firestoreMessage(from data: Data, status: Int) -> String {
        let details = firestoreErrorDetails(from: data)
        if status == 403 || details.contains("PERMISSION_DENIED") {
            return "O Firestore recusou o acesso. Confira se as regras atualizadas foram publicadas no projeto nexus-strike-e818e."
        }
        if status == 404 {
            return "O banco Firestore não foi encontrado. Confira se o banco (default) existe no projeto nexus-strike-e818e."
        }
        if details.contains("UNAUTHENTICATED") {
            return "Sua sessão expirou. Saia da conta e entre novamente."
        }
        let object = (try? JSONSerialization.jsonObject(with: data)) as? [String: Any]
        let error = object?["error"] as? [String: Any]
        let message = (error?["message"] as? String ?? details)
            .trimmingCharacters(in: .whitespacesAndNewlines)
        let diagnostic = message.isEmpty ? "sem detalhes do servidor" : String(message.prefix(240))
        return "Falha no Firestore (HTTP \(status)): \(diagnostic)"
    }

    private static func friendlyMessage(for code: String) -> String {
        switch code {
        case "EMAIL_EXISTS": return "Este e-mail já possui uma conta. Escolha Entrar."
        case "EMAIL_NOT_FOUND", "INVALID_LOGIN_CREDENTIALS", "INVALID_PASSWORD": return "E-mail ou senha incorretos."
        case "WEAK_PASSWORD : Password should be at least 6 characters": return "A senha precisa ter pelo menos 6 caracteres."
        case "USER_DISABLED": return "Esta conta foi desativada."
        case "INVALID_EMAIL": return "Digite um endereço de e-mail válido."
        case "TOO_MANY_ATTEMPTS_TRY_LATER": return "Muitas tentativas. Aguarde um pouco e tente novamente."
        case "OPERATION_NOT_ALLOWED": return "O login por e-mail e senha ainda não foi ativado no Firebase."
        default: return "Não foi possível concluir o acesso. Verifique os dados e tente novamente. (\(code))"
        }
    }

    private struct FirebaseErrorEnvelope: Decodable {
        struct FirebaseError: Decodable { let message: String }
        let error: FirebaseError
    }

    private enum AccountError: LocalizedError {
        case message(String)
        var errorDescription: String? {
            if case .message(let text) = self { return text }
            return nil
        }
    }

    private func saveRefreshToken(_ token: String) {
        saveKeychainValue(token, for: refreshTokenKey)
    }

    private func loadRefreshToken() -> String? {
        loadKeychainValue(for: refreshTokenKey)
    }

    private func saveUserID(_ value: String) {
        saveKeychainValue(value, for: userIDKey)
    }

    private func deleteRefreshToken() { deleteKeychainValue(for: refreshTokenKey) }
    private func deleteUserID() { deleteKeychainValue(for: userIDKey) }

    private func saveKeychainValue(_ value: String, for key: String) {
        let data = Data(value.utf8)
        let query: [String: Any] = [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: keychainService,
            kSecAttrAccount as String: key
        ]
        SecItemDelete(query as CFDictionary)
        var insert = query
        insert[kSecValueData as String] = data
        insert[kSecAttrAccessible as String] = kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly
        SecItemAdd(insert as CFDictionary, nil)
    }

    private func loadKeychainValue(for key: String) -> String? {
        let query: [String: Any] = [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: keychainService,
            kSecAttrAccount as String: key,
            kSecReturnData as String: true,
            kSecMatchLimit as String: kSecMatchLimitOne
        ]
        var result: CFTypeRef?
        guard SecItemCopyMatching(query as CFDictionary, &result) == errSecSuccess,
              let data = result as? Data else { return nil }
        return String(data: data, encoding: .utf8)
    }

    private func deleteKeychainValue(for key: String) {
        let query: [String: Any] = [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: keychainService,
            kSecAttrAccount as String: key
        ]
        SecItemDelete(query as CFDictionary)
    }
}
