import SwiftUI

struct AccountGateView: View {
    @StateObject private var account = AccountService()
    @State private var createMode = false
    @State private var email = ""
    @State private var password = ""
    @State private var confirmPassword = ""
    @State private var isWorking = false
    @State private var errorMessage = ""

    private let orange = Color(red: 1.0, green: 0.48, blue: 0.12)

    var body: some View {
        Group {
            if account.isCheckingSession {
                ZStack {
                    background
                    ProgressView("VERIFICANDO CONTA...").tint(orange).foregroundColor(.white)
                }
            } else if account.isAuthenticated {
                if account.isCheckingProfile {
                    ZStack {
                        background
                        ProgressView("CARREGANDO PERFIL...").tint(orange).foregroundColor(.white)
                    }
                } else if !account.profileError.isEmpty {
                    profileErrorScreen
                } else if account.hasUsername {
                    LobbyView(account: account)
                } else {
                    UsernameSetupView(account: account)
                }
            } else {
                accountScreen
            }
        }
        .preferredColorScheme(.dark)
        .task {
            // Decode the operator while session/profile checks are running.
            Task {
                // Warm the procedural operator and optional committed rifle for the lobby.
                await RealityKitAssetLoader.preloadLobbyOperator()
                await RealityKitAssetLoader.preloadLobbyRifle()
            }
            await account.restoreSession()
        }
    }


    private var profileErrorScreen: some View {
        ZStack {
            background
            VStack(spacing: 14) {
                Image(systemName: "wifi.exclamationmark").font(.system(size: 30)).foregroundColor(orange)
                Text("NÃO FOI POSSÍVEL CARREGAR O PERFIL")
                    .font(.system(size: 15, weight: .black, design: .rounded))
                    .foregroundColor(.white)
                Text(account.profileError)
                    .font(.system(size: 11))
                    .foregroundColor(.white.opacity(0.7))
                    .multilineTextAlignment(.center)
                Button {
                    Task { await account.loadPlayerProfile() }
                } label: {
                    Text("TENTAR NOVAMENTE")
                        .font(.system(size: 12, weight: .black))
                        .foregroundColor(.black)
                        .padding(.horizontal, 22)
                        .padding(.vertical, 12)
                        .background(orange)
                        .cornerRadius(8)
                }
            }
            .padding(24)
            .frame(maxWidth: 420)
        }
    }

    private var background: some View {
        LinearGradient(
            colors: [Color(red: 0.025, green: 0.04, blue: 0.05), Color(red: 0.09, green: 0.12, blue: 0.13), .black],
            startPoint: .topLeading,
            endPoint: .bottomTrailing
        ).ignoresSafeArea()
    }

    private var accountScreen: some View {
        GeometryReader { geo in
            ZStack {
                background
                ScrollView(.vertical, showsIndicators: false) {
                    VStack(spacing: 16) {
                        VStack(spacing: 5) {
                            HStack(spacing: 0) {
                                Text("NEXUS").foregroundColor(.white)
                                Text(" STRIKE").foregroundColor(orange)
                            }
                            .font(.system(size: min(geo.size.height * 0.09, 36), weight: .black, design: .rounded))

                            Text("OPERAÇÕES TÁTICAS")
                                .font(.system(size: 9, weight: .bold, design: .monospaced))
                                .foregroundColor(.white.opacity(0.48))
                        }
                        .padding(.top, 12)

                        VStack(alignment: .leading, spacing: 10) {
                            Text(createMode ? "CRIAR CONTA" : "BEM-VINDO DE VOLTA")
                                .font(.system(size: 19, weight: .black, design: .rounded))
                                .foregroundColor(.white)

                            Text(createMode ? "Crie sua conta de jogador." : "Entre para acessar seu operador.")
                                .font(.system(size: 11, weight: .medium))
                                .foregroundColor(.white.opacity(0.55))

                            HStack(spacing: 8) {
                                modeButton("ENTRAR", selected: !createMode) { switchMode(false) }
                                modeButton("CRIAR CONTA", selected: createMode) { switchMode(true) }
                            }
                            .padding(.bottom, 2)

                            VStack(alignment: .leading, spacing: 5) {
                                fieldLabel("E-MAIL / GMAIL")
                                TextField("seuemail@gmail.com", text: $email)
                                    .keyboardType(.emailAddress)
                                    .textContentType(.emailAddress)
                                    .textInputAutocapitalization(.never)
                                    .autocorrectionDisabled()
                                    .padding(.horizontal, 12)
                                    .frame(height: 41)
                                    .background(Color.white.opacity(0.07))
                                    .overlay(RoundedRectangle(cornerRadius: 8).stroke(Color.white.opacity(0.13)))
                                    .cornerRadius(8)
                            }

                            VStack(alignment: .leading, spacing: 5) {
                                fieldLabel("SENHA")
                                SecureField("Digite sua senha", text: $password)
                                    .textContentType(createMode ? .newPassword : .password)
                                    .padding(.horizontal, 12)
                                    .frame(height: 41)
                                    .background(Color.white.opacity(0.07))
                                    .overlay(RoundedRectangle(cornerRadius: 8).stroke(Color.white.opacity(0.13)))
                                    .cornerRadius(8)
                            }

                            if createMode {
                                VStack(alignment: .leading, spacing: 5) {
                                    fieldLabel("CONFIRMAR SENHA")
                                    SecureField("Digite a senha novamente", text: $confirmPassword)
                                        .textContentType(.newPassword)
                                        .padding(.horizontal, 12)
                                        .frame(height: 41)
                                        .background(Color.white.opacity(0.07))
                                        .overlay(RoundedRectangle(cornerRadius: 8).stroke(Color.white.opacity(0.13)))
                                        .cornerRadius(8)
                                }
                            }

                            if !errorMessage.isEmpty {
                                Text(errorMessage)
                                    .font(.system(size: 10, weight: .medium))
                                    .foregroundColor(Color(red: 1, green: 0.43, blue: 0.35))
                                    .fixedSize(horizontal: false, vertical: true)
                            }

                            Button(action: submit) {
                                HStack(spacing: 9) {
                                    if isWorking { ProgressView().tint(.black) }
                                    Text(isWorking ? "AGUARDE..." : (createMode ? "CRIAR MINHA CONTA" : "ENTRAR"))
                                        .font(.system(size: 12, weight: .black, design: .rounded))
                                    if !isWorking {
                                        Image(systemName: "arrow.right")
                                            .font(.system(size: 12, weight: .black))
                                    }
                                }
                                .foregroundColor(.black)
                                .frame(maxWidth: .infinity)
                                .frame(height: 44)
                                .background(orange)
                                .cornerRadius(9)
                            }
                            .disabled(isWorking)

                            Text("Conta própria do NEXUS STRIKE. Use seu e-mail e crie uma senha para o jogo; não é a senha do Google.")
                                .font(.system(size: 9))
                                .foregroundColor(.white.opacity(0.42))
                                .fixedSize(horizontal: false, vertical: true)
                        }
                        .padding(18)
                        .frame(maxWidth: 430)
                        .background(Color.white.opacity(0.045))
                        .overlay(RoundedRectangle(cornerRadius: 15).stroke(Color.white.opacity(0.10)))
                        .cornerRadius(15)

                        Text("ACESSO SEGURO • CONTA DE JOGADOR")
                            .font(.system(size: 8, weight: .bold, design: .monospaced))
                            .foregroundColor(.white.opacity(0.28))
                            .padding(.bottom, 12)
                    }
                    .frame(maxWidth: .infinity)
                    .frame(minHeight: geo.size.height)
                    .padding(.horizontal, 18)
                }
            }
        }
    }

    private let fortyEight: CGFloat = 48

    private func fieldLabel(_ value: String) -> some View {
        Text(value).font(.system(size: 9, weight: .black, design: .monospaced)).foregroundColor(orange)
    }

    private func modeButton(_ title: String, selected: Bool, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            Text(title).font(.system(size: 10, weight: .black, design: .rounded))
                .foregroundColor(selected ? .black : .white.opacity(0.65))
                .frame(maxWidth: .infinity).frame(height: 36)
                .background(selected ? orange : Color.white.opacity(0.06)).cornerRadius(7)
        }.buttonStyle(.plain)
    }

    private func switchMode(_ create: Bool) {
        createMode = create
        errorMessage = ""
        password = ""
        confirmPassword = ""
    }

    private func submit() {
        errorMessage = ""
        let cleanEmail = email.trimmingCharacters(in: .whitespacesAndNewlines).lowercased()
        guard cleanEmail.contains("@"), cleanEmail.split(separator: "@").last?.contains(".") == true else {
            errorMessage = "Digite um endereço de e-mail válido."
            return
        }
        guard password.count >= 6 else {
            errorMessage = "A senha precisa ter pelo menos 6 caracteres."
            return
        }
        if createMode && password != confirmPassword {
            errorMessage = "As senhas não coincidem."
            return
        }

        isWorking = true
        Task {
            defer { isWorking = false }
            do {
                if createMode {
                    try await account.createAccount(email: cleanEmail, password: password)
                } else {
                    try await account.signIn(email: cleanEmail, password: password)
                }
            } catch {
                errorMessage = error.localizedDescription
            }
        }
    }
}
