import SwiftUI
import UIKit

struct UsernameSetupView: View {
    @ObservedObject var account: AccountService
    @State private var username = ""
    @State private var isChecking = false
    @State private var isSaving = false
    @State private var isAvailable: Bool?
    @State private var message = ""
    @State private var messageIsError = false

    private let orange = Color(red: 1.0, green: 0.48, blue: 0.12)

    var body: some View {
        ZStack {
            LinearGradient(
                colors: [Color(red: 0.025, green: 0.04, blue: 0.05), Color(red: 0.09, green: 0.12, blue: 0.13), .black],
                startPoint: .topLeading,
                endPoint: .bottomTrailing
            ).ignoresSafeArea()

            ScrollView(.vertical, showsIndicators: false) {
            VStack(spacing: 15) {
                VStack(spacing: 4) {
                    HStack(spacing: 0) {
                        Text("NEXUS").foregroundColor(.white)
                        Text(" STRIKE").foregroundColor(orange)
                    }
                    .font(.system(size: 30, weight: .black, design: .rounded))
                    Text("IDENTIDADE DO OPERADOR")
                        .font(.system(size: 9, weight: .bold, design: .monospaced))
                        .foregroundColor(.white.opacity(0.48))
                }

                VStack(alignment: .leading, spacing: 12) {
                    Text("ESCOLHA SEU NOME")
                        .font(.system(size: 19, weight: .black, design: .rounded))
                        .foregroundColor(.white)
                    Text("Esse será seu nome público no jogo. Outros jogadores poderão encontrar você por ele ou pelo seu ID.")
                        .font(.system(size: 11))
                        .foregroundColor(.white.opacity(0.65))
                        .fixedSize(horizontal: false, vertical: true)

                    Text("NOME DE JOGADOR")
                        .font(.system(size: 9, weight: .black, design: .monospaced))
                        .foregroundColor(orange)
                    TextField("Ex.: SoldadoBR", text: $username)
                        .textInputAutocapitalization(.never)
                        .autocorrectionDisabled()
                        .textContentType(.nickname)
                        .padding(.horizontal, 12)
                        .frame(height: 44)
                        .background(Color.white.opacity(0.07))
                        .overlay(RoundedRectangle(cornerRadius: 8).stroke(Color.white.opacity(0.14)))
                        .cornerRadius(8)
                        .onChange(of: username) { _ in
                            isAvailable = nil
                            message = ""
                        }

                    Text("3 a 16 caracteres. Use letras sem acento, números ou _.")
                        .font(.system(size: 9))
                        .foregroundColor(.white.opacity(0.45))

                    if !message.isEmpty {
                        Text(message)
                            .font(.system(size: 10, weight: .semibold))
                            .foregroundColor(messageIsError ? Color(red: 1, green: 0.42, blue: 0.35) : .green)
                            .fixedSize(horizontal: false, vertical: true)
                    }

                    Button {
                        checkAvailability()
                    } label: {
                        HStack(spacing: 8) {
                            if isChecking { ProgressView().tint(orange) }
                            Text(isChecking ? "VERIFICANDO..." : "VERIFICAR DISPONIBILIDADE")
                                .font(.system(size: 10, weight: .black, design: .rounded))
                        }
                        .foregroundColor(orange)
                        .frame(maxWidth: .infinity)
                        .frame(height: 40)
                        .background(orange.opacity(0.10))
                        .overlay(RoundedRectangle(cornerRadius: 8).stroke(orange.opacity(0.45)))
                    }
                    .disabled(isChecking || isSaving)

                    Button {
                        saveUsername()
                    } label: {
                        HStack(spacing: 8) {
                            if isSaving { ProgressView().tint(.black) }
                            Text(isSaving ? "SALVANDO..." : "CONFIRMAR NOME")
                                .font(.system(size: 12, weight: .black, design: .rounded))
                            if !isSaving { Image(systemName: "arrow.right") }
                        }
                        .foregroundColor(.black)
                        .frame(maxWidth: .infinity)
                        .frame(height: 44)
                        .background(orange)
                        .cornerRadius(8)
                    }
                    .disabled(isChecking || isSaving)

                    Divider().overlay(Color.white.opacity(0.12))

                    Text("SEU ID PERMANENTE")
                        .font(.system(size: 9, weight: .black, design: .monospaced))
                        .foregroundColor(orange)
                    HStack {
                        Text(account.playerID)
                            .font(.system(size: 11, weight: .medium, design: .monospaced))
                            .foregroundColor(.white)
                            .lineLimit(1)
                            .minimumScaleFactor(0.7)
                        Spacer()
                        Button {
                            UIPasteboard.general.string = account.playerID
                        } label: {
                            Image(systemName: "doc.on.doc").foregroundColor(orange)
                        }
                    }
                    Text("Guarde esse código. Ele identifica sua conta mesmo se alguém não souber seu nome.")
                        .font(.system(size: 9))
                        .foregroundColor(.white.opacity(0.48))
                }
                .padding(18)
                .frame(maxWidth: 440)
                .background(Color.white.opacity(0.045))
                .overlay(RoundedRectangle(cornerRadius: 15).stroke(Color.white.opacity(0.10)))
                .cornerRadius(15)
            }
            .padding(.horizontal, 20)
            .padding(.vertical, 14)
            }
        }
        .preferredColorScheme(.dark)
    }

    private func checkAvailability() {
        message = ""
        isAvailable = nil
        isChecking = true
        Task {
            defer { isChecking = false }
            do {
                let available = try await account.checkUsernameAvailability(username)
                isAvailable = available
                messageIsError = !available
                message = available
                    ? "Nome disponível. Você pode confirmar."
                    : "Usuário existente. Escolha outro nome."
            } catch {
                messageIsError = true
                message = error.localizedDescription
            }
        }
    }

    private func saveUsername() {
        message = ""
        isSaving = true
        Task {
            defer { isSaving = false }
            do {
                try await account.claimUsername(username)
            } catch {
                messageIsError = true
                message = error.localizedDescription
            }
        }
    }
}
