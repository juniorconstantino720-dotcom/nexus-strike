extends Node3D
# NEXUS STRIKE (Godot) - FPS mobile, identidade propria.
# Bundle sempre com.nexusstrike.game. Sem haptics. Login nao alterado (perfil local).

# Grip medido dos bounds dos GLBs (eixo longo X ~1.9u, sem rig/clips: animacao procedural).
const WEAPONS := [
	{"nome":"SMG NEXUS","file":"res://assets/smg.glb","dano":18,"rpm":720.0,"pente":32,"reserva":128,"recarga":1.6,"zoom":55.0,"escala":0.62,"auto":true,"pos":Vector3(0,-0.01,-0.30),"maos_pos":Vector3(-0.03,-0.17,0.06),"maos_esc":0.165},
	{"nome":"AWP NEXUS","file":"res://assets/awp.glb","dano":95,"rpm":42.0,"pente":5,"reserva":25,"recarga":2.6,"zoom":32.0,"escala":0.72,"auto":false,"pos":Vector3(0,0.01,-0.36),"maos_pos":Vector3(-0.04,-0.16,0.05),"maos_esc":0.165},
	{"nome":"PISTOLA NEXUS","file":"res://assets/pistola.glb","dano":30,"rpm":380.0,"pente":12,"reserva":60,"recarga":1.3,"zoom":58.0,"escala":0.42,"auto":false,"pos":Vector3(0,-0.02,-0.24),"maos_pos":Vector3(-0.02,-0.14,0.05),"maos_esc":0.15},
	{"nome":"FACA NEXUS","file":"","dano":55,"rpm":110.0,"pente":0,"reserva":0,"recarga":0.0,"zoom":70.0,"escala":1.0,"auto":false,"pos":Vector3(0.02,-0.04,-0.30),"maos_pos":Vector3(-0.01,-0.13,0.05),"maos_esc":0.14},
]
var estado := "lobby" # lobby | partida | fim
var modo := "mata" # mata | defesa | treino
var arma_idx := 0
var municao := 32
var reserva := 128
var vida := 100.0
var pontos := 0
var mortes := 0
var onda := 1
var tempo := 0.0
var recarregando := 0.0
var tiro_cd := 0.0
var ads := false
var yaw := 0.0
var pitch := 0.0
var recoil := 0.0
var bob := 0.0
var hitmark := 0.0
var municoes := [32, 5, 12, 0]
var reservas := [128, 25, 60, 0]
var ads_t := 0.0
var troca_t := 0.0
var troca_pendente := -1
var swing_t := 0.0
var kick := 0.0
var dano_flash := 0.0
var msg := ""
var msg_t := 0.0

var cam: Camera3D
var player: CharacterBody3D
var viewmodel: Node3D
var arma_node: Node3D
var maos_node: Node3D
var muzzle: OmniLight3D
var lobby_root: Node3D
var mundo: Node3D
var operador: Node3D
var bots: Array = []
var tracers: Array = []
var rng := RandomNumberGenerator.new()

var ui: CanvasLayer
var lbl_titulo: Label
var lbl_info: Label
var lbl_hud: Label
var lbl_msg: Label
var lbl_mira: Label
var botoes_lobby: Array = []
var botoes_hud: Array = [] # {rect, id, label}
var toques := {} # index -> {pos, tipo}
var joy_vec := Vector2.ZERO
var joy_centro := Vector2.ZERO
var atirando := false
var audio_pool: Array = []
var audio_idx := 0
var passo_t := 0.0
var sons_cache := {}

func _ready() -> void:
	rng.randomize()
	Engine.max_fps = 60
	_ambiente()
	_mapa()
	_jogador()
	_lobby()
	_ui()
	for i in 16:
		var ap := AudioStreamPlayer.new()
		ap.bus = "Master"
		add_child(ap)
		audio_pool.append(ap)
	_mostrar_lobby()

func _mat(c: Color, rough := 0.85, metal := 0.0) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = c
	m.roughness = rough
	m.metallic = metal
	return m

func _ambiente() -> void:
	var we := WorldEnvironment.new()
	var env := Environment.new()
	var sky := Sky.new()
	var psm := ProceduralSkyMaterial.new()
	psm.sky_top_color = Color(0.16, 0.38, 0.75)
	psm.sky_horizon_color = Color(0.62, 0.72, 0.85)
	psm.ground_bottom_color = Color(0.12, 0.14, 0.18)
	psm.ground_horizon_color = Color(0.5, 0.58, 0.68)
	psm.sun_angle_max = 30.0
	sky.sky_material = psm
	env.sky = sky
	env.background_mode = Environment.BG_SKY
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.ambient_light_energy = 0.9
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.glow_enabled = true
	env.fog_enabled = true
	env.fog_light_color = Color(0.62, 0.7, 0.82)
	env.fog_density = 0.004
	we.environment = env
	add_child(we)
	var sol := DirectionalLight3D.new()
	sol.rotation_degrees = Vector3(-52, -35, 0)
	sol.light_energy = 1.35
	sol.light_color = Color(1, 0.93, 0.82)
	sol.shadow_enabled = true
	sol.directional_shadow_max_distance = 140.0
	add_child(sol)

func _box(pai: Node, pos: Vector3, tam: Vector3, cor: Color, colide := true, rough := 0.85) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = tam
	bm.material = _pbr(cor.lightened(0.25), 1.6)
	mi.mesh = bm
	mi.position = pos
	pai.add_child(mi)
	if colide:
		var sb := StaticBody3D.new()
		sb.position = pos
		var cs := CollisionShape3D.new()
		var bs := BoxShape3D.new()
		bs.size = tam
		cs.shape = bs
		sb.add_child(cs)
		pai.add_child(sb)
	return mi

func _pbr(cor: Color, uv := 2.0) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_texture = load("res://assets/asfalto-Color.jpg")
	m.normal_enabled = true
	m.normal_texture = load("res://assets/asfalto-NormalGL.jpg")
	m.roughness_texture = load("res://assets/asfalto-Roughness.jpg")
	m.uv1_scale = Vector3(uv, uv, 1)
	m.albedo_color = cor
	m.roughness = 0.92
	return m

func _tingir(n: Node, cor: Color) -> void:
	if n is MeshInstance3D:
		var mi := n as MeshInstance3D
		if mi.mesh:
			for i in mi.mesh.get_surface_count():
				var m = mi.mesh.surface_get_material(i)
				if m is StandardMaterial3D:
					var copia: StandardMaterial3D = m.duplicate()
					copia.albedo_color = cor
					mi.set_surface_override_material(i, copia)
	for f in n.get_children():
		_tingir(f, cor)

func _glb(path: String, escala: float) -> Node3D:
	var ps: PackedScene = load(path)
	var n: Node3D = ps.instantiate()
	n.scale = Vector3.ONE * escala
	return n

func _mapa() -> void:
	mundo = Node3D.new()
	add_child(mundo)
	# Terreno novo: patio industrial desertico "Patio Zero"
	var chao := MeshInstance3D.new()
	var pm := PlaneMesh.new()
	pm.size = Vector2(120, 120)
	var gm := StandardMaterial3D.new()
	gm.albedo_texture = load("res://assets/asfalto-Color.jpg")
	gm.normal_enabled = true
	gm.normal_texture = load("res://assets/asfalto-NormalGL.jpg")
	gm.roughness_texture = load("res://assets/asfalto-Roughness.jpg")
	gm.uv1_scale = Vector3(30, 30, 1)
	gm.albedo_color = Color(0.52, 0.55, 0.6)
	pm.material = gm
	chao.mesh = pm
	mundo.add_child(chao)
	var sb := StaticBody3D.new()
	var cs := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	bs.size = Vector3(120, 1, 120)
	cs.shape = bs
	cs.position.y = -0.5
	sb.add_child(cs)
	mundo.add_child(sb)
	# Muros perimetrais
	for d in [[0,-55,110,2],[0,55,110,2],[-55,0,2,110],[55,0,2,110]]:
		_box(mundo, Vector3(d[0], 3, d[1]), Vector3(d[2], 6, d[3]), Color(0.45,0.42,0.4))
	# Conteineres coloridos (cobertura)
	var cores := [Color(0.48,0.24,0.16), Color(0.2,0.32,0.42), Color(0.28,0.38,0.3), Color(0.52,0.42,0.22), Color(0.42,0.43,0.45)]
	var conts := [[-14,-10,0],[12,-16,1],[-20,8,1],[18,10,0],[0,-28,0],[-30,-26,1],[30,-4,1],[-6,22,0],[24,28,1],[-34,26,0],[6,2,1],[-2,-2,0]]
	for i in conts.size():
		var c = conts[i]
		var tam := Vector3(12, 3.2, 3) if c[2] == 0 else Vector3(3, 3.2, 12)
		_box(mundo, Vector3(c[0], 1.6, c[1]), tam, cores[i % cores.size()], true, 0.6)
		_box(mundo, Vector3(c[0], 3.35, c[1]), tam + Vector3(0.2, 0.15, 0.2), cores[i % cores.size()].darkened(0.3), false, 0.6)
		for r in 7:
			var off := -4.8 + r * 1.6
			var rp := Vector3(c[0] + off, 1.6, c[1] + 1.53) if c[2] == 0 else Vector3(c[0] + 1.53, 1.6, c[1] + off)
			var rt := Vector3(0.18, 3.0, 0.08) if c[2] == 0 else Vector3(0.08, 3.0, 0.18)
			_box(mundo, rp, rt, cores[i % cores.size()].darkened(0.35), false, 0.55)
	# Caixas e barreiras
	for i in 26:
		var x := rng.randf_range(-48, 48)
		var z := rng.randf_range(-48, 48)
		if abs(x) < 5 and z > 30: continue
		var s := rng.randf_range(1.2, 2.4)
		_box(mundo, Vector3(x, s/2, z), Vector3(s, s, s), Color(0.55,0.45,0.3).darkened(rng.randf()*0.25))
	# Torres de vigia
	for tp in [Vector3(-40,0,-40), Vector3(40,0,-40), Vector3(-40,0,36), Vector3(40,0,36)]:
		_box(mundo, tp + Vector3(0,3,0), Vector3(1,6,1), Color(0.35,0.3,0.28))
		_box(mundo, tp + Vector3(0,6.4,0), Vector3(4.5,0.4,4.5), Color(0.5,0.42,0.32))
		_box(mundo, tp + Vector3(0,7.6,0), Vector3(5,0.3,5), Color(0.7,0.35,0.15), false)
	# Predios Kenney ao fundo + props
	for i in 6:
		var b := _glb("res://assets/kenney/building-a.glb", 6.0)
		b.position = Vector3(-60 + i*24, 0, -72)
		b.rotation.y = rng.randf_range(-0.2, 0.2)
		_tingir(b, [Color(0.55,0.62,0.75), Color(0.72,0.58,0.48), Color(0.5,0.6,0.55)][i % 3])
		mundo.add_child(b)
	for i in 8:
		var t := _glb("res://assets/kenney/tree-large.glb", 2.2)
		t.position = Vector3(rng.randf_range(-50,50), 0, rng.randf_range(-50,50))
		mundo.add_child(t)
	for i in 10:
		var cone := _glb("res://assets/kenney/construction-cone.glb", 1.6)
		cone.position = Vector3(rng.randf_range(-45,45), 0, rng.randf_range(-45,45))
		mundo.add_child(cone)
	var dump := _glb("res://assets/kenney/dumpster.glb", 2.0)
	dump.position = Vector3(-24, 0, -34)
	mundo.add_child(dump)
	# Letreiro
	var letreiro := Label3D.new()
	letreiro.text = "NEXUS STRIKE"
	letreiro.font_size = 220
	letreiro.modulate = Color(1, 0.48, 0.1)
	letreiro.outline_size = 24
	letreiro.position = Vector3(0, 9, -54)
	mundo.add_child(letreiro)

func _jogador() -> void:
	player = CharacterBody3D.new()
	player.position = Vector3(0, 1.1, 42)
	var cs := CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = 0.38
	cap.height = 1.75
	cs.shape = cap
	player.add_child(cs)
	cam = Camera3D.new()
	cam.position = Vector3(0, 0.72, 0)
	cam.fov = 75
	cam.near = 0.05
	player.add_child(cam)
	add_child(player)
	# Viewmodel: maos + arma reaproveitados
	viewmodel = Node3D.new()
	viewmodel.position = Vector3(0.27, -0.27, -0.62)
	cam.add_child(viewmodel)
	maos_node = _glb("res://assets/maos-fps.glb", 0.15)
	maos_node.rotation_degrees = Vector3(0, 180, 0)
	viewmodel.add_child(maos_node)
	muzzle = OmniLight3D.new()
	muzzle.light_color = Color(1, 0.7, 0.3)
	muzzle.light_energy = 0
	muzzle.omni_range = 7
	muzzle.position = Vector3(0.24, -0.15, -1.2)
	cam.add_child(muzzle)
	_aplicar_arma(0)

func _trocar_arma(idx: int) -> void:
	# Baixa a arma atual e levanta a nova; municao de cada arma fica guardada.
	if idx == arma_idx or troca_pendente >= 0: return
	municoes[arma_idx] = municao
	reservas[arma_idx] = reserva
	troca_pendente = idx
	troca_t = 0.34
	ads = false
	atirando = false

func _aplicar_arma(idx: int) -> void:
	arma_idx = idx
	if arma_node: arma_node.queue_free()
	var w = WEAPONS[idx]
	if w.file == "":
		arma_node = _faca()
	else:
		arma_node = _glb(w.file, w.escala)
		arma_node.rotation_degrees = Vector3(0, 90, 0)
	arma_node.position = w.pos
	viewmodel.add_child(arma_node)
	maos_node.position = w.maos_pos
	maos_node.scale = Vector3.ONE * w.maos_esc
	municao = municoes[idx]
	reserva = reservas[idx]
	recarregando = 0

func _faca() -> Node3D:
	var raiz := Node3D.new()
	var lamina := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = Vector3(0.012, 0.055, 0.34)
	bm.material = _mat(Color(0.82, 0.86, 0.92), 0.25, 0.9)
	lamina.mesh = bm
	lamina.position = Vector3(0, 0.01, -0.20)
	lamina.rotation_degrees = Vector3(-6, 0, 0)
	raiz.add_child(lamina)
	var ponta := MeshInstance3D.new()
	var pm := PrismMesh.new()
	pm.size = Vector3(0.012, 0.055, 0.09)
	pm.material = bm.material
	ponta.mesh = pm
	ponta.position = Vector3(0, 0.028, -0.405)
	ponta.rotation_degrees = Vector3(90, 0, 0)
	raiz.add_child(ponta)
	var cabo := MeshInstance3D.new()
	var cm := CylinderMesh.new()
	cm.top_radius = 0.021; cm.bottom_radius = 0.024; cm.height = 0.13
	cm.material = _mat(Color(0.08, 0.08, 0.1), 0.7)
	cabo.mesh = cm
	cabo.position = Vector3(0, -0.01, 0.02)
	cabo.rotation_degrees = Vector3(78, 0, 0)
	raiz.add_child(cabo)
	var guarda := MeshInstance3D.new()
	var gm := BoxMesh.new()
	gm.size = Vector3(0.09, 0.015, 0.03)
	gm.material = _mat(Color(0.35, 0.36, 0.4), 0.35, 0.8)
	guarda.mesh = gm
	guarda.position = Vector3(0, -0.005, -0.035)
	raiz.add_child(guarda)
	return raiz

func _lobby() -> void:
	lobby_root = Node3D.new()
	add_child(lobby_root)
	# Fundo do lobby: conteineres + predios + neon (sem deserto/bloco cru)
	_box(lobby_root, Vector3(2.6, 1.6, 31.5), Vector3(14, 3.2, 3), Color(0.16,0.3,0.42), false, 0.55)
	_box(lobby_root, Vector3(-6, 1.6, 33), Vector3(3, 3.2, 10), Color(0.42,0.2,0.14), false, 0.55)
	_box(lobby_root, Vector3(11, 1.6, 33), Vector3(3, 3.2, 10), Color(0.24,0.34,0.26), false, 0.55)
	for i in 4:
		var b := _glb("res://assets/kenney/building-a.glb", 7.0)
		b.position = Vector3(-18 + i * 13, 0, 24)
		_tingir(b, [Color(0.5,0.6,0.78), Color(0.75,0.6,0.5), Color(0.48,0.62,0.58), Color(0.65,0.62,0.7)][i % 4])
		lobby_root.add_child(b)
	for jx in 9:
		for jy in 2:
			var jan := MeshInstance3D.new()
			var jm := BoxMesh.new()
			jm.size = Vector3(0.9, 0.55, 0.06)
			var jmat := StandardMaterial3D.new()
			jmat.albedo_color = Color(1, 0.78, 0.42)
			jmat.emission_enabled = true
			jmat.emission = Color(1, 0.68, 0.3)
			jmat.emission_energy_multiplier = 1.6
			jm.material = jmat
			jan.mesh = jm
			jan.position = Vector3(-3.4 + jx * 1.5, 2.1 + jy * 0.95, 33.05)
			lobby_root.add_child(jan)
	var neon := Label3D.new()
	neon.text = "NEXUS STRIKE"
	neon.font_size = 200
	neon.modulate = Color(1, 0.5, 0.12)
	neon.outline_size = 20
	neon.position = Vector3(2.6, 5.2, 31.2)
	lobby_root.add_child(neon)
	# Operador animado grande, perto da camera, arma na mao (sem T-pose)
	operador = _glb("res://assets/bot-animado2.glb", 1.25)
	operador.position = Vector3(2.6, 0.24, 36.8)
	operador.rotation.y = -0.35
	lobby_root.add_child(operador)
	var anim_op := _achar_anim(operador)
	if anim_op:
		for clip in ["apontar", "parado", "idle"]:
			if anim_op.has_animation(clip):
				anim_op.get_animation(clip).loop_mode = Animation.LOOP_LINEAR
				anim_op.play(clip)
				break
	var arma_lobby := _glb("res://assets/smg.glb", 0.42)
	arma_lobby.position = Vector3(0.22, 1.05, 0.34)
	arma_lobby.rotation_degrees = Vector3(0, 90, 0)
	operador.add_child(arma_lobby)
	_box(lobby_root, Vector3(2.6, 0.12, 36.8), Vector3(3.4, 0.24, 3.4), Color(0.08,0.11,0.18), false, 0.35)
	var foco := SpotLight3D.new()
	foco.position = Vector3(2.6, 6.5, 40.5)
	foco.rotation_degrees = Vector3(-48, 180, 0)
	foco.light_energy = 2.2
	foco.light_color = Color(1, 0.85, 0.7)
	foco.spot_range = 14.0
	lobby_root.add_child(foco)

func _label(txt: String, tam: int, cor := Color.WHITE) -> Label:
	var l := Label.new()
	l.text = txt
	l.add_theme_font_size_override("font_size", tam)
	l.add_theme_color_override("font_color", cor)
	l.add_theme_color_override("font_shadow_color", Color(0,0,0,0.8))
	l.add_theme_constant_override("shadow_offset_x", 2)
	l.add_theme_constant_override("shadow_offset_y", 2)
	l.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui.add_child(l)
	return l

func _ui() -> void:
	ui = CanvasLayer.new()
	add_child(ui)
	lbl_titulo = _label("", 84, Color(1,0.48,0.1))
	lbl_info = _label("", 34)
	lbl_hud = _label("", 36)
	lbl_msg = _label("", 44, Color(1,0.85,0.3))
	lbl_mira = _label("+", 44, Color(0.4,1,0.6))
	lbl_mira.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER

func _vp() -> Vector2:
	return get_viewport().get_visible_rect().size

func _desenhar_botoes() -> void:
	# Botoes sao Labels posicionados; hit-test proprio multi-touch.
	for b in botoes_lobby + botoes_hud:
		if is_instance_valid(b.label): b.label.queue_free()
	botoes_lobby.clear()
	botoes_hud.clear()
	var s := _vp()
	if estado == "lobby":
		var itens := [["▶ MATA-MATA (bots)","mata"],["🛡 DEFESA (ondas)","defesa"],["🎯 TREINO (alvos)","treino"],
			["🔫 ARMA: " + WEAPONS[arma_idx].nome,"arma"],["👤 junior9yz  •  @junior9yz","perfil"]]
		for i in itens.size():
			var r := Rect2(60, 300 + i*118, 560, 96)
			_botao(botoes_lobby, r, itens[i][0], itens[i][1], Color(0.08,0.14,0.28,0.92))
	elif estado == "partida":
		_botao(botoes_hud, Rect2(s.x-300, s.y-330, 240, 240), "FOGO", "fogo", Color(0.75,0.18,0.1,0.55))
		_botao(botoes_hud, Rect2(s.x-560, s.y-300, 180, 180), "MIRA", "ads", Color(0.1,0.28,0.55,0.55))
		_botao(botoes_hud, Rect2(s.x-330, s.y-560, 160, 160), "PULO", "pulo", Color(0.18,0.45,0.28,0.55))
		_botao(botoes_hud, Rect2(s.x-560, s.y-540, 160, 130), "RECARGA", "recarga", Color(0.45,0.36,0.12,0.55))
		_botao(botoes_hud, Rect2(s.x-250, 40, 190, 90), "ARMA", "arma", Color(0.1,0.14,0.28,0.85))
		_botao(botoes_hud, Rect2(40, 40, 150, 90), "II", "pausa", Color(0.1,0.14,0.28,0.85))
	elif estado == "fim":
		_botao(botoes_lobby, Rect2(s.x/2-300, s.y/2+120, 600, 110), "VOLTAR AO LOBBY", "lobby", Color(0.08,0.14,0.28,0.95))

func _botao(lista: Array, r: Rect2, txt: String, id: String, cor: Color) -> void:
	var l := _label(txt, 34 if txt.length() > 6 else 40)
	l.position = r.position
	l.size = r.size
	l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	l.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	var sb := StyleBoxFlat.new()
	sb.bg_color = cor
	sb.corner_radius_top_left = 24; sb.corner_radius_top_right = 24
	sb.corner_radius_bottom_left = 24; sb.corner_radius_bottom_right = 24
	sb.border_color = Color(1,0.55,0.15)
	sb.set_border_width_all(3)
	l.add_theme_stylebox_override("normal", sb)
	lista.append({"rect":r, "id":id, "label":l})

func _mostrar_lobby() -> void:
	estado = "lobby"
	lobby_root.visible = true
	viewmodel.visible = false
	player.position = Vector3(-2.2, 1.1, 42)
	player.velocity = Vector3.ZERO
	yaw = 0.18; pitch = -0.02
	_limpar_bots()
	_desenhar_botoes()

func _iniciar(m: String) -> void:
	modo = m
	estado = "partida"
	lobby_root.visible = false
	viewmodel.visible = true
	vida = 100; pontos = 0; mortes = 0; onda = 1; tempo = 0
	player.position = Vector3(0, 1.1, 42)
	player.velocity = Vector3.ZERO
	yaw = 0; pitch = 0
	municoes = [32, 5, 12, 0]
	reservas = [128, 25, 60, 0]
	troca_pendente = -1
	_aplicar_arma(arma_idx)
	_limpar_bots()
	var n := 5 if modo == "mata" else (4 if modo == "defesa" else 6)
	for i in n: _spawn_bot()
	msg = {"mata":"MATA-MATA: primeiro a 10 abates!","defesa":"DEFESA: sobreviva as ondas!","treino":"TREINO: acerte os alvos!"}[modo]
	msg_t = 3.5
	_desenhar_botoes()

func _limpar_bots() -> void:
	for b in bots:
		if is_instance_valid(b.node): b.node.queue_free()
	bots.clear()

func _achar_anim(n: Node) -> AnimationPlayer:
	if n is AnimationPlayer: return n
	for f in n.get_children():
		var a := _achar_anim(f)
		if a: return a
	return null

func _spawn_bot() -> void:
	var node := Node3D.new()
	var corpo := _glb("res://assets/bot-animado.glb" if bots.size() % 2 == 0 else "res://assets/bot-animado2.glb", 1.0)
	corpo.position.y = 0
	corpo.rotation.y = PI
	node.add_child(corpo)
	var anim := _achar_anim(corpo)
	if anim:
		var clip := "correr" if modo != "treino" else "parado"
		if anim.has_animation(clip):
			anim.get_animation(clip).loop_mode = Animation.LOOP_LINEAR
			anim.play(clip)
	var arma := _glb("res://assets/smg.glb", 0.4)
	arma.position = Vector3(0.25, 1.35, -0.35)
	arma.rotation_degrees = Vector3(0, 90, 0)
	node.add_child(arma)
	var ang := rng.randf_range(0, TAU)
	var dist := rng.randf_range(26, 44)
	node.position = Vector3(sin(ang)*dist, 0, -abs(cos(ang))*dist - 2)
	if modo == "treino":
		node.position = Vector3(rng.randf_range(-30,30), 0, rng.randf_range(-35,-8))
	add_child(node)
	bots.append({"node":node, "corpo":corpo, "anim":anim, "arma":arma, "vida":100.0, "cd":rng.randf_range(0.8,2.0), "morto":0.0, "vel":rng.randf_range(2.6,3.8), "fase":rng.randf_range(0,TAU), "flinch":0.0, "tiro_anim":0.0})

func _input(event: InputEvent) -> void:
	if event is InputEventScreenTouch:
		if event.pressed:
			_toque_down(event.index, event.position)
		else:
			_toque_up(event.index)
	elif event is InputEventScreenDrag:
		_toque_drag(event.index, event.position, event.relative)
	elif event is InputEventMouseButton:
		if event.pressed: _toque_down(999, event.position)
		else: _toque_up(999)
	elif event is InputEventMouseMotion and toques.has(999):
		_toque_drag(999, event.position, event.relative)

func _toque_down(idx: int, pos: Vector2) -> void:
	var lista := botoes_lobby if estado != "partida" else botoes_hud
	for b in lista:
		if b.rect.grow(14).has_point(pos):
			toques[idx] = {"pos":pos, "tipo":"botao", "id":b.id}
			_acao(b.id, true)
			return
	if estado == "partida":
		if pos.x < _vp().x * 0.42:
			joy_centro = pos
			toques[idx] = {"pos":pos, "tipo":"joy"}
		else:
			toques[idx] = {"pos":pos, "tipo":"olhar"}

func _toque_up(idx: int) -> void:
	if toques.has(idx):
		var t = toques[idx]
		if t.tipo == "botao": _acao(t.id, false)
		if t.tipo == "joy": joy_vec = Vector2.ZERO
		toques.erase(idx)

func _toque_drag(idx: int, pos: Vector2, rel: Vector2) -> void:
	if not toques.has(idx): return
	var t = toques[idx]
	t.pos = pos
	if t.tipo == "joy":
		joy_vec = ((pos - joy_centro) / 130.0).limit_length(1.0)
	elif t.tipo == "olhar":
		var sens := 0.0038 if not ads else 0.0022
		yaw -= rel.x * sens
		pitch = clamp(pitch - rel.y * sens, -1.35, 1.35)

func _acao(id: String, down: bool) -> void:
	if estado == "lobby" and down:
		if id in ["mata","defesa","treino"]:
			_sfx("clique", 0.6)
			_iniciar(id)
		elif id == "arma":
			_aplicar_arma((arma_idx + 1) % WEAPONS.size())
			_desenhar_botoes()
	elif estado == "fim" and down and id == "lobby":
		_mostrar_lobby()
	elif estado == "partida":
		match id:
			"fogo": atirando = down
			"ads": if down: ads = not ads
			"pulo": if down and player.is_on_floor(): player.velocity.y = 6.2
			"recarga": if down: _recarregar()
			"arma":
				if down:
					_sfx("troca", 0.6)
					_trocar_arma((arma_idx + 1) % WEAPONS.size())
			"pausa": if down: _mostrar_lobby()

func _recarregar() -> void:
	var w = WEAPONS[arma_idx]
	if w.file == "" or recarregando > 0 or municao >= w.pente or reserva <= 0: return
	recarregando = w.recarga
	_sfx("recarga_ini", 0.6)
	msg = "RECARREGANDO..."; msg_t = w.recarga

func _sfx(tipo: String, vol := 0.7, pitch_var := 1.0) -> void:
	if audio_pool.is_empty(): return
	if not sons_cache.has(tipo): sons_cache[tipo] = _gerar_som(tipo)
	var ap: AudioStreamPlayer = audio_pool[audio_idx]
	audio_idx = (audio_idx + 1) % audio_pool.size()
	ap.stream = sons_cache[tipo]
	ap.volume_db = linear_to_db(clamp(vol, 0.01, 0.9))
	ap.pitch_scale = pitch_var * rng.randf_range(0.97, 1.03)
	ap.play()

func _gerar_som(tipo: String) -> AudioStreamWAV:
	# Sintese 16-bit normalizada (sem estourar), envelope suave, por tipo.
	var cfg := {"smg":[0.16,190.0,0.75],"awp":[0.42,95.0,0.9],"pistola":[0.20,260.0,0.8],"faca":[0.14,700.0,0.35],"recarga_ini":[0.22,420.0,0.4],"recarga_fim":[0.18,650.0,0.45],"troca":[0.16,520.0,0.35],"hit":[0.07,1250.0,0.35],"headshot":[0.12,1700.0,0.45],"abate":[0.25,880.0,0.45],"vazio":[0.06,900.0,0.3],"passo":[0.09,130.0,0.22],"bot_tiro":[0.18,170.0,0.5],"clique":[0.07,800.0,0.3],"dano":[0.15,220.0,0.4],"pulo":[0.12,300.0,0.25]}
	var c: Array = cfg.get(tipo, [0.12, 440.0, 0.4])
	var dur: float = c[0]; var freq: float = c[1]; var amp: float = c[2]
	var rate := 44100
	var n := int(rate * dur)
	var data := PackedByteArray(); data.resize(n * 2)
	var ruido := 0.0
	for i in n:
		var t := float(i) / rate
		var u: float = float(i) / max(n - 1, 1)
		var env: float = pow(1.0 - u, 1.6) * min(u * 40.0, 1.0)
		ruido = ruido * 0.72 + rng.randf_range(-1.0, 1.0) * 0.28
		var corpo := sin(TAU * freq * t) * 0.55 + sin(TAU * freq * 0.5 * t) * 0.3
		var v := clamp((corpo + ruido * 0.65) * env * amp, -0.92, 0.92)
		data.encode_s16(i * 2, int(v * 32767.0))
	var wav := AudioStreamWAV.new()
	wav.format = AudioStreamWAV.FORMAT_16_BITS
	wav.mix_rate = rate
	wav.stereo = false
	wav.data = data
	return wav

func _atirar() -> void:
	var w = WEAPONS[arma_idx]
	if w.file == "":
		tiro_cd = 60.0 / w.rpm
		swing_t = 0.36
		_sfx("faca", 0.55)
		var dir_f := -cam.global_transform.basis.z
		for b in bots:
			if b.morto > 0: continue
			var centro: Vector3 = b.node.position + Vector3(0, 1.15, 0)
			if cam.global_position.distance_to(centro) < 2.6 and dir_f.dot((centro - cam.global_position).normalized()) > 0.55:
				b.vida -= w.dano
				b.flinch = 0.3
				hitmark = 0.22
				if b.vida <= 0: _matar_bot(b, false)
				break
		return
	if municao <= 0:
		_sfx("vazio", 0.55)
		_recarregar()
		tiro_cd = 0.3
		return
	municao -= 1
	tiro_cd = 60.0 / w.rpm
	recoil = min(recoil + 0.035, 0.12)
	kick = min(kick + 0.05, 0.11)
	muzzle.light_energy = 3.0
	_sfx(["smg","awp","pistola"][arma_idx], 0.85)
	var origem := cam.global_position
	var dir := -cam.global_transform.basis.z
	# Parede bloqueia?
	var query := PhysicsRayQueryParameters3D.create(origem, origem + dir * 160)
	query.exclude = [player.get_rid()]
	var hit := get_world_3d().direct_space_state.intersect_ray(query)
	var dist_parede := 160.0
	if hit: dist_parede = origem.distance_to(hit.position)
	# Bot mais perto da mira
	var melhor = null
	var melhor_t := 160.0
	for b in bots:
		if b.morto > 0: continue
		var centro: Vector3 = b.node.position + Vector3(0, 1.15, 0)
		var t := (centro - origem).dot(dir)
		if t < 1 or t > dist_parede: continue
		var perto := origem + dir * t
		if perto.distance_to(centro) < 0.62 and t < melhor_t:
			melhor = b; melhor_t = t
	var fim := origem + dir * (melhor_t if melhor else dist_parede)
	_tracer(origem + dir * 1.2 + Vector3(0,-0.12,0), fim, Color(1,0.8,0.3))
	if melhor:
		var headshot: bool = (origem + dir * melhor_t).y > melhor.node.position.y + 1.55
		melhor.vida -= w.dano * (2.0 if headshot else 1.0)
		melhor.flinch = 0.28
		hitmark = 0.22
		_sfx("headshot" if headshot else "hit", 0.6)
		if melhor.vida <= 0:
			_matar_bot(melhor, headshot)

func _matar_bot(b, headshot: bool) -> void:
	_sfx("abate", 0.65)
	b.morto = 2.2
	pontos += 1
	msg = "ABATE! +" + str(pontos) + ("  HEADSHOT!" if headshot else "")
	msg_t = 1.6
	if modo == "mata" and pontos >= 10: _fim(true)
	if modo == "treino" and pontos >= 12: _fim(true)

func _tracer(a: Vector3, b: Vector3, cor: Color) -> void:
	var mi := MeshInstance3D.new()
	var im := ImmediateMesh.new()
	im.surface_begin(Mesh.PRIMITIVE_LINES)
	im.surface_set_color(cor)
	im.surface_add_vertex(a)
	im.surface_add_vertex(b)
	im.surface_end()
	mi.mesh = im
	var m := StandardMaterial3D.new()
	m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	m.vertex_color_use_as_albedo = true
	mi.material_override = m
	add_child(mi)
	tracers.append({"node":mi, "t":0.07})

func _fim(venceu: bool) -> void:
	estado = "fim"
	atirando = false
	msg = ("VITORIA! " if venceu else "DERROTA. ") + "Abates: " + str(pontos) + "  Mortes: " + str(mortes)
	msg_t = 999
	_desenhar_botoes()

func _process(delta: float) -> void:
	if msg_t > 0 and msg_t < 900: msg_t -= delta
	if hitmark > 0: hitmark -= delta
	if dano_flash > 0: dano_flash -= delta
	muzzle.light_energy = max(0.0, muzzle.light_energy - delta * 30)
	for i in range(tracers.size() - 1, -1, -1):
		tracers[i].t -= delta
		if tracers[i].t <= 0:
			tracers[i].node.queue_free()
			tracers.remove_at(i)
	if estado == "lobby":
		operador.rotation.y = -0.35 + sin(Time.get_ticks_msec() / 1000.0 * 0.45) * 0.18
		operador.position.y = 0.24 + sin(Time.get_ticks_msec() / 1000.0 * 1.8) * 0.015
		player.rotation.y = yaw
		cam.rotation.x = pitch
		_atualizar_ui()
		return
	if estado != "partida":
		_atualizar_ui()
		return
	tempo += delta
	tiro_cd -= delta
	if recarregando > 0:
		recarregando -= delta
		if recarregando <= 0:
			var w = WEAPONS[arma_idx]
			var falta: int = min(w.pente - municao, reserva)
			municao += falta
			reserva -= falta
			_sfx("recarga_fim", 0.65)
	if atirando and tiro_cd <= 0:
		_atirar()
		if not WEAPONS[arma_idx].auto: atirando = false
	# Teclado (QA/desktop)
	var kb := Vector2.ZERO
	if Input.is_physical_key_pressed(KEY_A): kb.x -= 1
	if Input.is_physical_key_pressed(KEY_D): kb.x += 1
	if Input.is_physical_key_pressed(KEY_W): kb.y -= 1
	if Input.is_physical_key_pressed(KEY_S): kb.y += 1
	if Input.is_physical_key_pressed(KEY_R): _recarregar()
	if Input.is_physical_key_pressed(KEY_SPACE) and player.is_on_floor(): player.velocity.y = 6.2
	var mv := joy_vec + kb
	if mv.length() > 1: mv = mv.normalized()
	var vel := 6.4 if not ads else 3.6
	var frente := -player.global_transform.basis.z
	var direita := player.global_transform.basis.x
	var dir_mov := (direita * mv.x - frente * mv.y)
	dir_mov.y = 0
	player.velocity.x = dir_mov.x * vel
	player.velocity.z = dir_mov.z * vel
	if player.is_on_floor():
		if player.velocity.y < 0: player.velocity.y = -0.5
	else:
		player.velocity.y = max(player.velocity.y - 18.0 * delta, -14.0)
	player.floor_snap_length = 0.45
	player.move_and_slide()
	if player.position.y < -3.0:
		player.position = Vector3(0, 1.6, 42)
		player.velocity = Vector3.ZERO
		pitch = 0
	passo_t -= delta
	if mv.length() > 0.25 and player.is_on_floor() and passo_t <= 0:
		passo_t = 0.36
		_sfx("passo", 0.4)
	player.position.x = clamp(player.position.x, -52, 52)
	player.position.z = clamp(player.position.z, -52, 52)
	player.rotation.y = yaw
	recoil = max(0.0, recoil - delta * 0.25)
	cam.rotation.x = pitch + recoil
	cam.fov = lerpf(cam.fov, lerpf(75.0, WEAPONS[arma_idx].zoom, ads_t), delta * 10)
	bob += delta * (mv.length() * 9.0)
	ads_t = move_toward(ads_t, 1.0 if ads else 0.0, delta * 7.0)
	kick = max(0.0, kick - delta * 0.45)
	if swing_t > 0: swing_t -= delta
	var troca_dip := 0.0
	if troca_t > 0:
		troca_t -= delta
		var prog: float = 1.0 - max(troca_t, 0.0) / 0.34
		troca_dip = sin(prog * PI) * 0.34
		if prog >= 0.5 and troca_pendente >= 0:
			_aplicar_arma(troca_pendente)
			troca_pendente = -1
	var rec_dip := 0.0
	var rec_tilt := 0.0
	if recarregando > 0:
		var rp: float = 1.0 - recarregando / WEAPONS[arma_idx].recarga
		rec_dip = sin(rp * PI) * 0.13
		rec_tilt = sin(rp * PI) * 0.55
	var swing: float = sin(clamp(1.0 - swing_t / 0.36, 0.0, 1.0) * PI) if swing_t > 0 else 0.0
	var base := Vector3(0.27, -0.27, -0.62).lerp(Vector3(0, -0.21, -0.58), ads_t)
	viewmodel.position = base
	viewmodel.position.y += sin(bob) * 0.014 * mv.length() * (1.0 - ads_t) + sin(tempo * 1.7) * 0.004 - troca_dip - rec_dip
	viewmodel.position.x += cos(bob * 0.5) * 0.01 * mv.length() * (1.0 - ads_t) - swing * 0.22
	viewmodel.position.z += kick - swing * 0.18
	viewmodel.rotation = Vector3(recoil * 2.2 - rec_tilt * 0.6 - swing * 0.9, swing * 0.7, rec_tilt + sin(bob * 0.5) * 0.02 * mv.length())
	var w_atual = WEAPONS[arma_idx]
	maos_node.position = w_atual.maos_pos + Vector3(0, -rec_dip * 0.7, rec_dip * 0.4)
	maos_node.rotation_degrees = Vector3(-18.0 + rec_tilt * 35.0, 180, 0)
	_bots(delta)
	_atualizar_ui()

func _bots(delta: float) -> void:
	var vivos := 0
	for b in bots:
		if b.morto > 0:
			b.morto -= delta
			# Morte: colapsa e afunda, sem girar o corpo inteiro.
			var mp: float = clamp(1.0 - b.morto / 2.2, 0.0, 1.0)
			if b.anim: b.anim.stop()
			b.corpo.rotation.x = -mp * 1.45
			b.node.position.y = -mp * 0.25
			if b.morto <= 0:
				if modo == "defesa":
					b.node.queue_free()
					bots.erase(b)
				else:
					b.vida = 100
					b.corpo.rotation = Vector3(0, PI, 0)
					if b.anim and b.anim.has_animation("correr"): b.anim.play("correr")
					b.node.position.y = 0
					var ang := rng.randf_range(0, TAU)
					b.node.position = Vector3(sin(ang)*rng.randf_range(28,44), 0, -abs(cos(ang))*36)
			continue
		vivos += 1
		var node: Node3D = b.node
		var alvo := player.position
		node.look_at(Vector3(alvo.x, 0, alvo.z), Vector3.UP)
		var dist := node.position.distance_to(Vector3(alvo.x, 0, alvo.z))
		if modo != "treino" and dist > 9.0:
			var d := (Vector3(alvo.x,0,alvo.z) - node.position).normalized()
			# desvia de conteineres simples: desliza lateral se bloqueado
			var q := PhysicsRayQueryParameters3D.create(node.position + Vector3(0,1,0), node.position + Vector3(0,1,0) + d * 2.2)
			if get_world_3d().direct_space_state.intersect_ray(q):
				d = d.rotated(Vector3.UP, 1.1)
			node.position += d * b.vel * delta
			# Andar procedural: inclinacao a frente, balanco lateral e passo sutil.
			var passo := sin(tempo * 8.5 + b.fase)
			b.corpo.position.y = abs(passo) * 0.02
			b.corpo.rotation = Vector3(0.10, PI, passo * 0.045)
			b.arma.position = Vector3(0.25, 1.35 + passo * 0.02, -0.35)
		if b.flinch > 0:
			b.flinch -= delta
			b.corpo.rotation.x -= b.flinch * 0.55
			b.corpo.position.z = b.flinch * 0.25
		else:
			b.corpo.position.z = 0
		if b.tiro_anim > 0:
			b.tiro_anim -= delta
			b.arma.position.z = -0.35 + b.tiro_anim * 0.35
			b.arma.rotation_degrees.x = -b.tiro_anim * 28.0
		if modo != "treino":
			b.cd -= delta
			if b.cd <= 0 and dist < 55:
				b.cd = rng.randf_range(0.7, 1.5)
				b.tiro_anim = 0.22
				var origem: Vector3 = node.position + Vector3(0, 1.4, 0)
				var destino := player.position + Vector3(rng.randf_range(-0.7,0.7), rng.randf_range(0.2,1.2), rng.randf_range(-0.7,0.7))
				var q := PhysicsRayQueryParameters3D.create(origem, destino)
				var hit := get_world_3d().direct_space_state.intersect_ray(q)
				_tracer(origem, destino, Color(1,0.35,0.25))
				_sfx("bot_tiro", clamp(14.0 / max(player.position.distance_to(b.node.position), 4.0), 0.08, 0.55))
				if not hit or hit.collider == player:
					if rng.randf() < clamp(1.15 - dist / 60.0, 0.25, 0.85):
						vida -= rng.randf_range(6, 13)
						dano_flash = 0.3
						if vida <= 0:
							mortes += 1
							if modo == "defesa":
								_fim(false)
							else:
								vida = 100
								player.position = Vector3(rng.randf_range(-20,20), 1.6, 42)
								player.velocity = Vector3.ZERO
								pitch = 0
								msg = "Voce caiu! Renascendo..."
								msg_t = 2.0
	if modo == "defesa" and vivos == 0 and estado == "partida":
		onda += 1
		if onda > 5:
			_fim(true)
		else:
			msg = "ONDA " + str(onda) + "!"
			msg_t = 2.5
			vida = min(100, vida + 35)
			reserva += 60
			for i in 3 + onda: _spawn_bot()

func _atualizar_ui() -> void:
	var s := _vp()
	if estado == "lobby":
		lbl_titulo.text = "NEXUS STRIKE"
		lbl_titulo.position = Vector2(60, 60)
		lbl_info.text = "FPS tatico Godot  •  junior9yz\nArma: " + WEAPONS[arma_idx].nome + "  •  Mapa novo: Patio Zero"
		lbl_info.position = Vector2(60, 175)
		lbl_hud.text = ""
		lbl_mira.text = ""
	elif estado == "partida":
		lbl_titulo.text = ""
		lbl_info.text = ""
		var extra := ""
		if modo == "defesa": extra = "  ONDA " + str(onda) + "/5"
		lbl_hud.text = "❤ " + str(int(max(vida,0))) + "   🎯 " + str(pontos) + "   💀 " + str(mortes) + extra + "\n" + WEAPONS[arma_idx].nome + "  " + str(municao) + "/" + str(reserva) + (("  RECARREGANDO" if recarregando > 0 else ""))
		lbl_hud.position = Vector2(40, s.y - 150)
		lbl_mira.text = "✕" if hitmark > 0 else "+"
		lbl_mira.add_theme_color_override("font_color", Color(1,0.3,0.2) if hitmark > 0 else Color(0.4,1,0.6))
		lbl_mira.position = Vector2(s.x/2 - 30, s.y/2 - 34)
		lbl_mira.size = Vector2(60, 60)
	else:
		lbl_titulo.text = "FIM DE JOGO"
		lbl_titulo.position = Vector2(s.x/2 - 280, s.y/2 - 220)
		lbl_hud.text = ""
		lbl_mira.text = ""
	lbl_msg.text = msg if msg_t > 0 else ""
	lbl_msg.position = Vector2(s.x/2 - 500, 130)
	lbl_msg.size = Vector2(1000, 70)
	lbl_msg.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	if dano_flash > 0:
		lbl_mira.text = "✕"
		lbl_mira.add_theme_color_override("font_color", Color(1,0.15,0.1))
