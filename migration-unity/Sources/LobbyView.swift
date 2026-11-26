import SwiftUI
import UIKit

struct LobbyView: View {
    @ObservedObject var account: AccountService
    @AppStorage("nexus.lookSensitivity") private var sensitivity = 1.0
    @State private var showSettings = false
    @State private var showProfile = false
    @State private var startGame = false

    private let orange = Color(red: 1.0, green: 0.48, blue: 0.12)

    var body: some View {
        ZStack {
            LinearGradient(colors: [Color(red: 0.035, green: 0.055, blue: 0.07), Color(red: 0.10, green: 0.13, blue: 0.14), .black], startPoint: .topLeading, endPoint: .bottomTrailing).ignoresSafeArea()
            GeometryReader { geo in
                HStack(spacing: 0) {
                    VStack(alignment: .leading, spacing: 16) {
                        HStack(spacing: 8) {
                            Image(systemName: "person.crop.square.fill").font(.system(size: 22)).foregroundStyle(orange)
                            Text("PERFIL").font(.system(size: 12, weight: .black, design: .rounded))
                        }
                        Button { showProfile = true } label: {
                            VStack(alignment: .leading, spacing: 8) {
                                Circle().fill(Color.white.opacity(0.08)).frame(width: 58, height: 58)
                                    .overlay(Image(systemName: "person.fill").font(.system(size: 27)).foregroundStyle(.white.opacity(0.8)))
                                Text(account.username.uppercased()).font(.system(size: 13, weight: .black, design: .rounded)).foregroundStyle(.white).lineLimit(1)
                                Text("JOGADOR ONLINE").font(.system(size: 9, weight: .bold, design: .monospaced)).foregroundStyle(.green)
                            }.frame(maxWidth: .infinity, alignment: .leading).padding(14)
                                .background(Color.white.opacity(0.055)).overlay(RoundedRectangle(cornerRadius: 12).stroke(Color.white.opacity(0.12))).clipShape(RoundedRectangle(cornerRadius: 12))
                        }.buttonStyle(.plain)
                        Button { showProfile = true } label: {
                            Label("CONTA / SAIR", systemImage: "person.badge.key").font(.system(size: 10, weight: .bold)).foregroundStyle(.white.opacity(0.78))
                        }
                        Spacer()
                        Button { showSettings = true } label: {
                            Label("CONFIGURAÇÕES", systemImage: "gearshape.fill").font(.system(size: 10, weight: .bold)).foregroundStyle(.white.opacity(0.82))
                        }
                    }
                    .padding(.leading, 22).padding(.vertical, 22).frame(width: geo.size.width * 0.25, alignment: .leading)

                    VStack(spacing: 8) {
                        HStack(spacing: 0) {
                            Text("NEXUS").foregroundColor(.white)
                            Text(" STRIKE").foregroundColor(orange)
                        }.font(.system(size: 24, weight: .black, design: .rounded))
                        Text("OPERAÇÕES TÁTICAS").font(.system(size: 9, weight: .bold, design: .monospaced)).foregroundStyle(.white.opacity(0.45))
                        Spacer()
                        SoldierLobbyPreview()
                            .frame(width: min(geo.size.height * 0.66, 350),
                                   height: min(geo.size.height * 0.76, 410))
                            .frame(maxWidth: .infinity, alignment: .center)
                        Text("OPERADOR • CLASSE ASSALTO").font(.system(size: 10, weight: .bold, design: .monospaced)).foregroundStyle(.white.opacity(0.55))
                        Spacer()
                    }.frame(maxWidth: .infinity).padding(.vertical, 18)

                    VStack(alignment: .trailing, spacing: 12) {
                        HStack(spacing: 6) {
                            Circle().fill(Color.green).frame(width: 6, height: 6)
                            Text("SISTEMA PRONTO").font(.system(size: 9, weight: .bold, design: .monospaced)).foregroundStyle(.green)
                        }
                        Spacer()
                        Button { startGame = true } label: {
                            HStack(spacing: 12) {
                                VStack(alignment: .leading, spacing: 3) {
                                    Text("INICIAR").font(.system(size: 15, weight: .black, design: .rounded))
                                    Text("PARTIDA").font(.system(size: 10, weight: .bold, design: .monospaced)).opacity(0.72)
                                }
                                Image(systemName: "arrow.right.circle.fill").font(.system(size: 27))
                            }.foregroundStyle(.black).padding(.horizontal, 18).padding(.vertical, 13)
                                .background(orange).clipShape(RoundedRectangle(cornerRadius: 10))
                        }.buttonStyle(.plain)
                        Text("TREINO • DESERTO").font(.system(size: 8, weight: .bold, design: .monospaced)).foregroundStyle(.white.opacity(0.45))
                    }.padding(.trailing, 22).padding(.vertical, 22).frame(width: geo.size.width * 0.25, alignment: .trailing)
                }
            }
        }
        .preferredColorScheme(.dark)
        .fullScreenCover(isPresented: $startGame) { HUDView() }
        .sheet(isPresented: $showSettings) { settingsSheet }
        .sheet(isPresented: $showProfile) { profileSheet }
    }

    private var settingsSheet: some View {
        NavigationView {
            Form {
                Section("SENSIBILIDADE") {
                    HStack {
                        Text("Câmera")
                        Slider(value: $sensitivity, in: 0.4...2.5, step: 0.05)
                        Text(String(format: "%.2fx", sensitivity)).monospacedDigit().frame(width: 48)
                    }
                    Text("Afeta a velocidade de rotação da câmera durante a partida.").font(.caption).foregroundStyle(.secondary)
                }
                Section("CONTROLES") {
                    Label("Joystick esquerdo: movimentação", systemImage: "joystick")
                    Label("Lado direito: câmera", systemImage: "hand.draw")
                    Label("Botões: mira, tiro, agachar e recarregar", systemImage: "gamecontroller")
                }
                Section("ÁUDIO E GRÁFICOS") {
                    Text("Os controles avançados dessas categorias serão habilitados quando forem conectados aos sistemas de áudio e renderização, evitando opções que não façam efeito.")
                        .font(.caption).foregroundStyle(.secondary)
                }
            }
            .navigationTitle("Configurações")
            .toolbar { ToolbarItem(placement: .confirmationAction) { Button("Concluir") { showSettings = false } } }
        }.preferredColorScheme(.dark)
    }

    private var profileSheet: some View {
        NavigationView {
            Form {
                Section("NOME PÚBLICO") {
                    Text(account.username)
                    Text("Seu nome é exclusivo e fica vinculado à sua conta. Para evitar duplicatas, a alteração de nome será feita pelo sistema online.")
                        .font(.caption).foregroundStyle(.secondary)
                }
                Section("ID DE JOGADOR") {
                    Text(account.playerID)
                        .font(.system(.footnote, design: .monospaced))
                        .textSelection(.enabled)
                    Button {
                        UIPasteboard.general.string = account.playerID
                    } label: {
                        Label("Copiar meu ID", systemImage: "doc.on.doc")
                    }
                }
                Section("CONTA NEXUS STRIKE") {
                    Text(account.email).font(.caption).foregroundStyle(.secondary)
                    Button("Sair da conta", role: .destructive) {
                        account.signOut()
                    }
                }
                Section {
                    Text("Seu nome público e seu ID são vinculados à conta NEXUS STRIKE e permanecem iguais em outros aparelhos.")
                        .font(.caption).foregroundStyle(.secondary)
                }
            }
            .navigationTitle("Perfil")
            .toolbar { ToolbarItem(placement: .confirmationAction) { Button("Salvar") { showProfile = false } } }
        }.preferredColorScheme(.dark)
    }
}

