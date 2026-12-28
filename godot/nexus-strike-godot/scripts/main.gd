extends Node3D
# NEXUS STRIKE (Godot) - FPS mobile, identidade propria.
# Bundle sempre com.nexusstrike.game. Sem haptics. Login nao alterado (perfil local).

# Bounds medidos dos GLBs (comprimento X ~1.90u em todas; alturas SMG 0.77, AWP 0.38,
# pistola 1.27). Boca: SMG em +X (cano fino x +0.47..+0.71); AWP e pistola em -X
# (cano fino x -0.95..-0.47 / grip descendo em x +0.47..+0.95). Por isso rot_y difere:
# com 90 graus para todas, AWP/pistola apontavam para a camera. Escala menor que a 365
# (SMG tinha 0.48m de altura, pistola 0.53m) mantendo o grip no mesmo ponto das maos:
# centro_z = grip_z - 0.55 * escala. Sem rig/clips nas armas: animacao procedural.
const WEAPONS := [
	{"nome":"SMG NEXUS","file":"res://assets/smg.glb","tipo":"tiro","som":"smg","dano":18,"rpm":720.0,"pente":32,"reserva":128,"recarga":1.6,"zoom":55.0,"escala":0.40,"rot_y":90.0,"dispersao":0.014,"auto":true,"recuo":0.030,"ads_vel":8.5,"pos":Vector3(0,0.0,-0.10),"maos_pos":Vector3(-0.02,-0.065,0.03),"maos_esc":0.14},
	{"nome":"AWP NEXUS","file":"res://assets/awp.glb","tipo":"tiro","som":"awp","dano":95,"rpm":42.0,"pente":5,"reserva":25,"recarga":2.6,"zoom":32.0,"escala":0.44,"rot_y":-90.0,"dispersao":0.022,"auto":false,"recuo":0.110,"ads_vel":5.0,"pos":Vector3(0,0.01,-0.14),"maos_pos":Vector3(-0.03,-0.055,0.03),"maos_esc":0.14},
	{"nome":"PISTOLA NEXUS","file":"res://assets/pistola.glb","tipo":"tiro","som":"pistola","dano":30,"rpm":380.0,"pente":12,"reserva":60,"recarga":1.3,"zoom":58.0,"escala":0.27,"rot_y":-90.0,"dispersao":0.011,"auto":false,"recuo":0.045,"ads_vel":9.5,"pos":Vector3(0,-0.01,-0.08),"maos_pos":Vector3(-0.01,-0.075,0.02),"maos_esc":0.135},
	{"nome":"FACA NEXUS","file":"","tipo":"melee","som":"faca","dano":55,"rpm":110.0,"pente":0,"reserva":0,"recarga":0.0,"zoom":70.0,"escala":1.0,"rot_y":0.0,"dispersao":0.0,"auto":false,"recuo":0.0,"ads_vel":10.0,"pos":Vector3(0.03,-0.105,-0.15),"maos_pos":Vector3(0.0,-0.105,0.02),"maos_esc":0.13},
	# Rifle/shotgun/granada procedurais proprios (sem asset de site sem licenca/rig provados).
	{"nome":"RIFLE NEXUS","file":"","tipo":"tiro","som":"rifle","dano":34,"rpm":540.0,"pente":25,"reserva":100,"recarga":2.0,"zoom":48.0,"escala":1.0,"rot_y":0.0,"dispersao":0.008,"auto":true,"recuo":0.052,"ads_vel":7.0,"pos":Vector3(0,-0.02,-0.18),"maos_pos":Vector3(-0.02,-0.07,0.03),"maos_esc":0.14},
	{"nome":"SHOTGUN NEXUS","file":"","tipo":"tiro","som":"shotgun","dano":14,"rpm":75.0,"pente":6,"reserva":36,"recarga":2.4,"zoom":60.0,"escala":1.0,"rot_y":0.0,"dispersao":0.045,"auto":false,"recuo":0.12,"ads_vel":6.0,"pos":Vector3(0,-0.02,-0.18),"maos_pos":Vector3(-0.02,-0.07,0.03),"maos_esc":0.14,"balas":7},
	{"nome":"GRANADA NEXUS","file":"","tipo":"granada","som":"granada","dano":90,"rpm":55.0,"pente":3,"reserva":6,"recarga":0.8,"zoom":70.0,"escala":1.0,"rot_y":0.0,"dispersao":0.0,"auto":false,"recuo":0.0,"ads_vel":10.0,"pos":Vector3(0.04,-0.09,-0.16),"maos_pos":Vector3(0.0,-0.09,0.02),"maos_esc":0.13},
]
var estado := "lobby" # lobby | partida | pausa | fim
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
var yaw_alvo := 0.0
var pitch_alvo := 0.0
var sens_idx := 1 # 0 baixa, 1 normal, 2 alta
var vel_suave := Vector2.ZERO
var hitmark_abate := 0.0
var recoil := 0.0
var bob := 0.0
var hitmark := 0.0
var municoes := [32, 5, 12, 0, 25, 6, 3]
var reservas := [128, 25, 60, 0, 100, 36, 6]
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
var arma_lobby: Node3D
var bots: Array = []
var obstaculos: Array = [] # Rect2 no plano XZ (conteineres), p/ spawn sem nascer dentro
var _mat_cache := {}
var _box_mesh: BoxMesh
var _tracer_mat: StandardMaterial3D
var _ui_cache := {}
var _mira_estado := ""
var tracers: Array = []
var tracer_pool: Array = []
var rng := RandomNumberGenerator.new()

var ui: CanvasLayer
var lbl_titulo: Label
var lbl_info: Label
var lbl_hud: Label
var lbl_msg: Label
var lbl_mira: Label
var lbl_chat: Label
var botoes_lobby: Array = []
var botoes_hud: Array = [] # {rect, id, label}
var toques := {} # index -> {pos, tipo}
var joy_vec := Vector2.ZERO
var joy_centro := Vector2.ZERO
var joy_ativo := false
var joy_base: Label
var joy_knob: Label
var dano_rect: ColorRect
var scope_rect: ColorRect
var atirando := false
var audio_pool: Array = []
var audio_idx := 0
var passo_t := 0.0
var sons_cache := {}
var hud_offsets := {} # id -> Vector2 salvo pelo editor de HUD
var editor_arrastando := ""
var editor_offset_toque := Vector2.ZERO
var recompensa_total := 0
var qualidade := 1 # 0 leve, 1 equilibrada, 2 alta
var skin_idx := 0
var killfeed: Array = []
var barris: Array = []
var lbl_feed: Label
var lobby_fundo: TextureRect
var lbl_mapa: Label
var sol_ref: DirectionalLight3D
var luvas_node: Node3D
var painel_tipo := ""
var painel_rect: Panel
var lbl_painel: Label
var lbl_painel_corpo: Label
var avatar_rect: TextureRect
var lobby_bg: ColorRect
var lbl_moedas: Label
var minimapa: Panel
var minimapa_dots: Array = []
var barra_vida_bg: ColorRect
var barra_vida: ColorRect
var stats := {"partidas":0,"abates":0,"mortes":0,"vitorias":0}
var historico: Array = []
var melhor_modo := "-"
var sens_fina := 1.0
var volume_som := 0.8
var mira_cor_idx := 0
var botoes_esc := 1.0
var dia_recompensa := ""
var fase := "aquecimento" # aquecimento | combate
var fase_t := 0.0
var round_atual := 1
var rounds_vencidos := 0
var ultimo_tiro_pos := Vector3.ZERO
var ultimo_tiro_t := -99.0
var granadas: Array = []
var flash_t := 0.0
var equip_t := 0.0
var lobby_fundo_cover: TextureRect
var flash_rect: ColorRect
var minimapa_zonas: Array = []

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
	for tipo in ["smg","awp","pistola","faca","recarga_ini","recarga_fim","troca","hit","headshot","abate","vazio","passo","bot_tiro","clique","dano","pulo","vitoria","derrota","rifle","shotgun","granada","explosao","flash"]:
		sons_cache[tipo] = _gerar_som(tipo)
	get_viewport().size_changed.connect(_desenhar_botoes)
	_carregar_prefs()
	_aplicar_qualidade()
	_aplicar_skin()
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
	psm.sky_top_color = Color(0.08, 0.30, 0.72)
	psm.sky_horizon_color = Color(0.32, 0.52, 0.78)
	psm.ground_bottom_color = Color(0.12, 0.14, 0.18)
	psm.ground_horizon_color = Color(0.28, 0.34, 0.44)
	psm.sun_angle_max = 30.0
	sky.sky_material = psm
	env.sky = sky
	env.background_mode = Environment.BG_SKY
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.ambient_light_energy = 0.34
	env.tonemap_exposure = 0.92
	env.adjustment_enabled = true
	env.adjustment_saturation = 1.12
	env.adjustment_contrast = 1.14
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.glow_enabled = false # glow custa caro no mobile; emissao continua visivel
	env.fog_enabled = true
	env.fog_light_color = Color(0.38, 0.52, 0.72)
	env.fog_density = 0.00055
	we.environment = env
	add_child(we)
	var sol := DirectionalLight3D.new()
	sol.rotation_degrees = Vector3(-52, -35, 0)
	sol.light_energy = 1.12
	sol.light_color = Color(1, 0.93, 0.82)
	sol.shadow_enabled = true
	sol.directional_shadow_max_distance = 90.0
	sol.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS
	sol_ref = sol
	add_child(sol)

func _box_tex(pai: Node, pos: Vector3, tam: Vector3, cor: Color, colide := true) -> MeshInstance3D:
	var mi := _box(pai, pos, tam, cor, colide, 0.8)
	mi.material_override = _pbr(cor.lightened(0.55), 2.6)
	return mi

func _box(pai: Node, pos: Vector3, tam: Vector3, cor: Color, colide := true, rough := 0.85) -> MeshInstance3D:
	# Mesh unitaria e material em cache: antes cada caixa criava BoxMesh + material
	# novos (~150 materiais), trocando estado de render a cada draw call.
	if _box_mesh == null:
		_box_mesh = BoxMesh.new()
		_box_mesh.size = Vector3.ONE
	var mi := MeshInstance3D.new()
	mi.mesh = _box_mesh
	mi.material_override = _mat(cor, rough)
	mi.scale = tam
	mi.position = pos
	pai.add_child(mi)
	if colide:
		_colisao(pai, pos, tam)
	return mi

func _colisao(pai: Node, pos: Vector3, tam: Vector3, rot_y := 0.0) -> void:
	var sb := StaticBody3D.new()
	sb.position = pos
	sb.rotation.y = rot_y
	var cs := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	bs.size = tam
	cs.shape = bs
	sb.add_child(cs)
	pai.add_child(sb)

func _pbr(cor: Color, uv := 2.0) -> StandardMaterial3D:
	var chave := str(cor) + "|" + str(uv)
	if _mat_cache.has(chave):
		return _mat_cache[chave]
	var m := StandardMaterial3D.new()
	m.albedo_texture = load("res://assets/asfalto-Color.jpg")
	m.normal_enabled = true
	m.normal_texture = load("res://assets/asfalto-NormalGL.jpg")
	m.roughness_texture = load("res://assets/asfalto-Roughness.jpg")
	m.uv1_scale = Vector3(uv, uv, 1)
	m.albedo_color = cor
	m.roughness = 0.92
	_mat_cache[chave] = m
	return m

func _pos_livre(p: Vector3, margem: float) -> bool:
	if abs(p.x) > 50.0 or abs(p.z) > 50.0:
		return false
	for r in obstaculos:
		if r.grow(margem).has_point(Vector2(p.x, p.z)):
			return false
	return true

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
	if ps == null:
		# Asset faltando nao pode derrubar o jogo inteiro em cascata de Nil.
		push_error("Asset nao carregou: " + path)
		return Node3D.new()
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
	gm.uv1_scale = Vector3(46, 46, 1)
	gm.albedo_color = Color(0.46, 0.43, 0.38)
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
		_box_tex(mundo, Vector3(d[0], 3, d[1]), Vector3(d[2], 6, d[3]), Color(0.42,0.4,0.38))
	# Conteineres coloridos (cobertura)
	var cores := [Color(0.42,0.2,0.12), Color(0.13,0.27,0.4), Color(0.18,0.32,0.26), Color(0.48,0.34,0.14), Color(0.26,0.3,0.35)]
	var conts := [[-14,-10,0],[12,-16,1],[-20,8,1],[18,10,0],[0,-28,0],[-30,-26,1],[30,-4,1],[-6,22,0],[24,28,1],[-34,26,0],[6,2,1],[-2,-2,0]]
	for i in conts.size():
		var c = conts[i]
		var tam := Vector3(12, 3.2, 3) if c[2] == 0 else Vector3(3, 3.2, 12)
		obstaculos.append(Rect2(c[0] - tam.x / 2.0, c[1] - tam.z / 2.0, tam.x, tam.z))
		_box_tex(mundo, Vector3(c[0], 1.6, c[1]), tam, cores[i % cores.size()])
		_box(mundo, Vector3(c[0], 3.35, c[1]), tam + Vector3(0.2, 0.15, 0.2), cores[i % cores.size()].darkened(0.3), false, 0.6)
		for r in 7:
			var off := -4.8 + r * 1.6
			var rp := Vector3(c[0] + off, 1.6, c[1] + 1.53) if c[2] == 0 else Vector3(c[0] + 1.53, 1.6, c[1] + off)
			var rt := Vector3(0.18, 3.0, 0.08) if c[2] == 0 else Vector3(0.08, 3.0, 0.18)
			_box(mundo, rp, rt, cores[i % cores.size()].darkened(0.35), false, 0.55)
		# Porta/janela escuras p/ quebrar a parede lisa do conteiner
		var porta_pos := Vector3(c[0] - 3.6, 1.25, c[1] + 1.56) if c[2] == 0 else Vector3(c[0] + 1.56, 1.25, c[1] - 3.6)
		var porta_tam := Vector3(1.15, 2.3, 0.08) if c[2] == 0 else Vector3(0.08, 2.3, 1.15)
		_box(mundo, porta_pos, porta_tam, Color(0.08,0.1,0.14), false, 0.4)
		var jan_pos := Vector3(c[0] + 2.8, 2.15, c[1] + 1.56) if c[2] == 0 else Vector3(c[0] + 1.56, 2.15, c[1] + 2.8)
		var jan_tam := Vector3(1.5, 0.85, 0.08) if c[2] == 0 else Vector3(0.08, 0.85, 1.5)
		_box(mundo, jan_pos, jan_tam, Color(0.55,0.78,0.92), false, 0.2)
	# Caixas: nunca dentro de conteiner nem em cima do spawn (antes nasciam dentro)
	for i in 26:
		var pos := Vector3.ZERO
		var ok := false
		for tentativa in 10:
			pos = Vector3(rng.randf_range(-48, 48), 0, rng.randf_range(-48, 48))
			if _pos_livre(pos, 1.6) and pos.distance_to(Vector3(0, 0, 42)) > 8.0:
				ok = true
				break
		if not ok: continue
		var s := rng.randf_range(1.2, 2.4)
		_box(mundo, Vector3(pos.x, s / 2.0, pos.z), Vector3(s, s, s), Color(0.55,0.45,0.3).darkened(rng.randf()*0.25))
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
		# Tinta clara: multiplica a paleta colormap sem apagar janela/parede.
		_tingir(b, [Color(0.82,0.9,1.0), Color(1.0,0.88,0.78), Color(0.84,0.98,0.9)][i % 3])
		mundo.add_child(b)
	# Props Kenney medidos: arvore 0.77u, cone 0.094u, dumpster 0.25u, barreira 0.13u.
	# Nas escalas da 365 viravam miniatura (cone de 15cm, dumpster de 50cm).
	for i in 8:
		var lado := rng.randi_range(0, 3)
		var pos := Vector3(rng.randf_range(-50, 50), 0, -50.0) if lado == 0 else (Vector3(rng.randf_range(-50, 50), 0, 50.0) if lado == 1 else (Vector3(-50.0, 0, rng.randf_range(-50, 50)) if lado == 2 else Vector3(50.0, 0, rng.randf_range(-50, 50))))
		if not _pos_livre(pos, 1.8) or pos.distance_to(Vector3(0, 0, 42)) < 9.0: continue
		var t := _glb("res://assets/kenney/tree-large.glb", 4.4) # ~3.4m
		t.position = pos
		t.rotation.y = rng.randf_range(0, TAU)
		mundo.add_child(t)
		_colisao(mundo, pos + Vector3(0, 1.1, 0), Vector3(0.45, 2.2, 0.45))
	for i in 10:
		var pos := Vector3(rng.randf_range(-45, 45), 0, rng.randf_range(-45, 45))
		if not _pos_livre(pos, 0.6): continue
		var cone := _glb("res://assets/kenney/construction-cone.glb", 4.0) # ~0.38m
		cone.position = pos
		mundo.add_child(cone)
	for i in 6:
		var pos := Vector3(rng.randf_range(-44, 44), 0, rng.randf_range(-44, 30))
		if not _pos_livre(pos, 2.0) or pos.distance_to(Vector3(0, 0, 42)) < 10.0: continue
		var bar := _glb("res://assets/kenney/construction-barrier.glb", 7.0) # ~0.95x0.91x1.58m
		bar.position = pos
		bar.rotation.y = rng.randf_range(0, TAU)
		mundo.add_child(bar)
		_colisao(mundo, pos + Vector3(0, 0.45, 0), Vector3(0.95, 0.91, 1.58), bar.rotation.y)
	var dump := _glb("res://assets/kenney/dumpster.glb", 4.2) # ~1.6x1.05x1.55m
	dump.position = Vector3(-24, 0.19, -34) # min.y do GLB e -0.045: compensa p/ nao afundar
	mundo.add_child(dump)
	_colisao(mundo, Vector3(-24, 0.52, -34), Vector3(1.6, 1.05, 1.55))
	# Faixa central de rua: segmentos finos e apagados (antes: linha amarela
	# gigante de 96m atravessando o mapa no video da 373).
	for i in 16:
		_box(mundo, Vector3(0, 0.015, -45.0 + i * 6.0), Vector3(0.22, 0.03, 2.6), Color(0.72,0.66,0.5), false, 0.8)
	for pp in [Vector3(-36,0,-20), Vector3(36,0,-20), Vector3(-36,0,24), Vector3(36,0,24)]:
		_box(mundo, pp + Vector3(0,2.6,0), Vector3(0.22,5.2,0.22), Color(0.16,0.18,0.22))
		var lamp := OmniLight3D.new()
		lamp.position = pp + Vector3(0,5.3,0)
		lamp.light_color = Color(1,0.82,0.55)
		lamp.light_energy = 0.55
		lamp.omni_range = 13.0
		lamp.shadow_enabled = false
		mundo.add_child(lamp)
		_box(mundo, pp + Vector3(0,5.3,0), Vector3(0.7,0.16,0.7), Color(1,0.8,0.45), false, 0.3)
	for bp in [Vector3(-10,0,-18), Vector3(14,0,4), Vector3(-26,0,14), Vector3(28,0,-30), Vector3(2,0,-38)]:
		if not _pos_livre(bp, 1.0): continue
		var barril := MeshInstance3D.new()
		var cm2 := CylinderMesh.new()
		cm2.top_radius = 0.42; cm2.bottom_radius = 0.42; cm2.height = 1.05
		cm2.material = _mat(Color(0.75,0.22,0.1), 0.5, 0.1)
		barril.mesh = cm2
		barril.position = bp + Vector3(0, 0.53, 0)
		mundo.add_child(barril)
		_colisao(mundo, bp + Vector3(0,0.53,0), Vector3(0.85,1.05,0.85))
		barris.append({"node":barril, "pos":bp, "vivo":true})
	# Props Poly Haven CC0 medidos: crate 0.93x0.36x0.68 (escala 1.7 = cobertura
	# 1.58x0.61x1.16m), ammo box 0.09x0.18x0.26 (escala 2.2). Creditos em CREDITOS.md.
	for cp in [Vector3(-18,0,-4), Vector3(20,0,16), Vector3(-8,0,30), Vector3(34,0,-12), Vector3(-38,0,-32)]:
		if not _pos_livre(cp, 1.2): continue
		var crate := _glb("res://assets/polyhaven/old_military_crate/old_military_crate_1k.gltf", 1.7)
		crate.position = cp + Vector3(0, 0.17, 0)
		crate.rotation.y = rng.randf_range(0, TAU)
		mundo.add_child(crate)
		_colisao(mundo, cp + Vector3(0,0.3,0), Vector3(1.58,0.61,1.16), crate.rotation.y)
	for ap2 in [Vector3(-4,0,36), Vector3(16,0,-24), Vector3(-30,0,2)]:
		var ab := _glb("res://assets/polyhaven/ammo_box/ammo_box_1k.gltf", 2.2)
		ab.position = ap2 + Vector3(0, 0.05, 0)
		ab.rotation.y = rng.randf_range(0, TAU)
		mundo.add_child(ab)
	_zonas_mapa()
	# Letreiro
	var letreiro := Label3D.new()
	letreiro.text = "NEXUS STRIKE"
	letreiro.font_size = 220
	letreiro.modulate = Color(1, 0.48, 0.1)
	letreiro.outline_size = 24
	letreiro.position = Vector3(0, 9, -54)
	mundo.add_child(letreiro)

func _placa(txt: String, pos: Vector3, rot_y := 0.0) -> void:
	var l := Label3D.new()
	l.text = txt
	l.font_size = 150
	l.pixel_size = 0.007
	l.modulate = Color(1, 0.62, 0.18)
	l.outline_size = 18
	l.position = pos
	_box(mundo, pos + Vector3(-1.6, -pos.y / 2.0, -0.15), Vector3(0.18, pos.y, 0.18), Color(0.14,0.16,0.2), false)
	_box(mundo, pos + Vector3(1.6, -pos.y / 2.0, -0.15), Vector3(0.18, pos.y, 0.18), Color(0.14,0.16,0.2), false)
	l.rotation.y = rot_y
	mundo.add_child(l)

func _zonas_mapa() -> void:
	# Zonas de verdade: rua central, galpao com entrada, telhado com rampa/escada,
	# becos laterais. Colisao em tudo; obstaculos p/ spawn nao nascer dentro.
	# GALPAO (norte): paredes com abertura de entrada virada p/ o spawn.
	var gz := -40.0
	_box_tex(mundo, Vector3(-9, 3, gz), Vector3(14, 6, 1.2), Color(0.34,0.38,0.44))
	_box_tex(mundo, Vector3(9, 3, gz), Vector3(14, 6, 1.2), Color(0.34,0.38,0.44))
	_box(mundo, Vector3(0, 5.2, gz), Vector3(5, 1.6, 1.2), Color(0.3,0.34,0.4))
	_box(mundo, Vector3(-16, 3, gz - 7), Vector3(1.2, 6, 15), Color(0.33,0.37,0.43))
	_box(mundo, Vector3(16, 3, gz - 7), Vector3(1.2, 6, 15), Color(0.33,0.37,0.43))
	_box(mundo, Vector3(0, 6.3, gz - 7), Vector3(33, 0.5, 16), Color(0.22,0.25,0.3), false)
	obstaculos.append(Rect2(-16.6, gz - 1, 14.5, 2.2))
	obstaculos.append(Rect2(2.1, gz - 1, 14.5, 2.2))
	_placa("GALPAO", Vector3(0, 7.2, gz + 0.8))
	for lx in [-10.0, 0.0, 10.0]:
		var lamp := OmniLight3D.new()
		lamp.position = Vector3(lx, 5.4, gz - 7)
		lamp.light_color = Color(1, 0.85, 0.6)
		lamp.light_energy = 0.8
		lamp.omni_range = 16.0
		mundo.add_child(lamp)
	# TELHADO (leste): plataforma 3.2m com rampa de acesso + degraus visuais + grade.
	var tx := 38.0
	_box_tex(mundo, Vector3(tx, 1.6, -18), Vector3(16, 3.2, 14), Color(0.4,0.36,0.32))
	obstaculos.append(Rect2(tx - 8, -25, 16, 14))
	_box(mundo, Vector3(tx + 7.6, 3.7, -18), Vector3(0.35, 1.0, 14), Color(0.2,0.22,0.26), false)
	_box(mundo, Vector3(tx, 3.7, -24.6), Vector3(16, 1.0, 0.35), Color(0.2,0.22,0.26), false)
	_placa("TELHADO", Vector3(tx, 5.4, -10.6))
	# Rampa: degraus visuais + colisor inclinado continuo (sobe andando).
	for i in 8:
		_box(mundo, Vector3(tx - 8 - 0.9 - i * 1.15, 0.2 + i * 0.4, -18), Vector3(1.2, 0.4 + i * 0.8, 4.5), Color(0.48,0.44,0.4), false)
	var rampa := StaticBody3D.new()
	rampa.position = Vector3(tx - 13.2, 1.45, -18)
	rampa.rotation.z = atan2(3.2, 9.2)
	var rcs := CollisionShape3D.new()
	var rbs := BoxShape3D.new()
	rbs.size = Vector3(10.2, 0.35, 4.5)
	rcs.shape = rbs
	rampa.add_child(rcs)
	mundo.add_child(rampa)
	# BECOS (oeste): paredes em L formando corredores estreitos.
	for bz in [-26.0, -8.0, 12.0]:
		_box_tex(mundo, Vector3(-38, 2.4, bz), Vector3(18, 4.8, 1.1), Color(0.38,0.32,0.28))
		_box(mundo, Vector3(-29.5, 2.4, bz + 5), Vector3(1.1, 4.8, 11), Color(0.37,0.32,0.29))
		obstaculos.append(Rect2(-47, bz - 0.8, 18, 1.6))
	_placa("BECO", Vector3(-38, 5.6, -6.8))
	# RUA central: faixas de pedestre + placas.
	for i in 6:
		_box(mundo, Vector3(-7.5 + i * 3.0, 0.03, 18), Vector3(1.8, 0.05, 5), Color(0.92,0.92,0.9), false, 0.7)
	_placa("RUA ZERO", Vector3(0, 3.4, 24))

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
	viewmodel.position = Vector3(0.17, -0.18, -0.46)
	cam.add_child(viewmodel)
	# Maos medidas: dedos no centro em z -0.92..-0.40, antebracos nas laterais ate
	# z +0.93. Ou seja, ja vem em convencao FPS (dedos p/ frente, antebraco p/ a
	# camera); a rotacao Y 180 da 365 invertia isso. Sem rotacao Y.
	maos_node = _glb("res://assets/maos-fps.glb", 0.145)
	maos_node.rotation_degrees = Vector3(-8, 0, 0)
	viewmodel.add_child(maos_node)
	maos_node.visible = false # GLB virava braco-tubo solto no video 372; luva fecha o grip
	_tingir(maos_node, Color(0.32,0.34,0.38))
	luvas_node = Node3D.new()
	viewmodel.add_child(luvas_node)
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
	recarregando = 0.0 # trocar cancela a recarga sem perder municao guardada
	if msg == "RECARREGANDO...":
		msg_t = 0.0

func _aplicar_arma(idx: int) -> void:
	arma_idx = idx
	if arma_node: arma_node.queue_free()
	var w = WEAPONS[idx]
	if w.file == "":
		arma_node = _faca() if w.tipo == "melee" else _arma_procedural(idx)
	else:
		arma_node = _glb(w.file, w.escala)
		arma_node.rotation_degrees = Vector3(0, w.rot_y, 0)
	arma_node.position = w.pos
	viewmodel.add_child(arma_node)
	_aplicar_skin()
	maos_node.position = w.maos_pos + Vector3(0, 0.01, 0.055)
	# Antebraco encurtado em Z: tubo camuflado nao domina a tela (print 370).
	maos_node.scale = Vector3(w.maos_esc, w.maos_esc, w.maos_esc * 0.60)
	_montar_luvas(idx)
	municao = municoes[idx]
	reserva = reservas[idx]
	recarregando = 0
	equip_t = 0.32 # animacao de sacar: sobe do dip ate a posicao

func _luva(pos: Vector3, rot_z: float) -> Node3D:
	# Luva tatica escura em escala real (373: bolha azul gigante + cilindro
	# horizontal). Palma achatada, 4 dedos enrolados no grip, polegar lateral,
	# antebraco fino descendo p/ tras e saindo do quadro.
	var raiz := Node3D.new()
	raiz.position = pos
	raiz.rotation.z = rot_z
	var mat_luva := _mat(Color(0.07,0.08,0.10), 0.8)
	var mat_det := _mat(Color(0.13,0.15,0.13), 0.85)
	var palma := MeshInstance3D.new()
	var sm := SphereMesh.new()
	sm.radius = 0.034; sm.height = 0.068; sm.radial_segments = 14; sm.rings = 8
	sm.material = mat_luva
	palma.mesh = sm
	palma.scale = Vector3(0.75, 1.0, 1.3)
	raiz.add_child(palma)
	for i in 4:
		var dedo := MeshInstance3D.new()
		var cm := CapsuleMesh.new()
		cm.radius = 0.0085; cm.height = 0.042; cm.radial_segments = 8
		cm.material = mat_luva
		dedo.mesh = cm
		var ang := -0.85 + i * 0.5
		dedo.position = Vector3(sin(ang) * 0.032, -cos(ang) * 0.026 + 0.010, -0.024 + i * 0.017)
		dedo.rotation_degrees = Vector3(15, 0, rad_to_deg(ang) * 0.8)
		raiz.add_child(dedo)
	var polegar := MeshInstance3D.new()
	var pm2 := CapsuleMesh.new()
	pm2.radius = 0.0095; pm2.height = 0.046; pm2.radial_segments = 8
	pm2.material = mat_det
	polegar.mesh = pm2
	polegar.position = Vector3(-0.036, 0.016, -0.008)
	polegar.rotation_degrees = Vector3(-30, 0, 45)
	raiz.add_child(polegar)
	# Antebraco: cilindro fino inclinado p/ baixo e p/ a camera, manga escura.
	var punho := MeshInstance3D.new()
	var cm3 := CylinderMesh.new()
	cm3.top_radius = 0.026; cm3.bottom_radius = 0.034; cm3.height = 0.30
	cm3.material = mat_det
	punho.mesh = cm3
	punho.position = Vector3(0.045, -0.13, 0.10)
	punho.rotation_degrees = Vector3(38, 0, -20)
	raiz.add_child(punho)
	return raiz

func _montar_luvas(idx: int) -> void:
	if luvas_node == null: return
	for f in luvas_node.get_children(): f.queue_free()
	# Grip medido no render: direita sob o receptor/gatilho, esquerda no
	# foregrip. Sem escala 1.45 (373: luva maior que a arma).
	var dir_pos: Vector3 = [Vector3(0.01,-0.10,0.0), Vector3(0.01,-0.095,0.0), Vector3(0.005,-0.10,0.01), Vector3(0.035,-0.115,0.02), Vector3(0.01,-0.10,0.0), Vector3(0.01,-0.10,0.0), Vector3(0.04,-0.10,0.01)][idx]
	luvas_node.add_child(_luva(dir_pos, -0.15))
	if idx in [0, 4, 5]:
		luvas_node.add_child(_luva(Vector3(-0.01,-0.075,-0.30), 0.3))
	elif idx == 1:
		luvas_node.add_child(_luva(Vector3(-0.01,-0.07,-0.34), 0.3))
	elif idx == 2:
		luvas_node.add_child(_luva(Vector3(-0.02,-0.125,0.04), 0.5))

func _peca(pai: Node, tam: Vector3, pos: Vector3, cor: Color, rot := Vector3.ZERO) -> void:
	var mi := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = tam
	bm.material = _mat(cor, 0.5, 0.12)
	mi.mesh = bm
	mi.position = pos
	mi.rotation_degrees = rot
	pai.add_child(mi)

func _arma_procedural(idx: int) -> Node3D:
	# Rifle/shotgun/granada proprios por codigo: sem asset sem licenca provada.
	var raiz := Node3D.new()
	var metal := Color(0.13,0.14,0.17)
	var det := Color(0.85,0.42,0.10)
	if idx == 6:
		var corpo := MeshInstance3D.new()
		var sm := SphereMesh.new()
		sm.radius = 0.045; sm.height = 0.1; sm.radial_segments = 16; sm.rings = 10
		sm.material = _mat(Color(0.2,0.32,0.2), 0.55, 0.3)
		corpo.mesh = sm
		raiz.add_child(corpo)
		_peca(raiz, Vector3(0.03,0.035,0.03), Vector3(0,0.06,0), metal)
		_peca(raiz, Vector3(0.07,0.008,0.02), Vector3(0.02,0.075,0), det, Vector3(0,0,-18))
		return raiz
	var comp := 0.62 if idx == 4 else 0.56
	_peca(raiz, Vector3(0.045,0.075,comp*0.55), Vector3(0,0,-comp*0.18), metal) # corpo
	_peca(raiz, Vector3(0.028,0.028,comp*0.5), Vector3(0,0.018,-comp*0.62), metal) # cano
	_peca(raiz, Vector3(0.05,0.09,0.16), Vector3(0,-0.01,-comp*0.42), Color(0.2,0.16,0.12)) # foregrip
	_peca(raiz, Vector3(0.04,0.13,0.055), Vector3(0,-0.09,0.02), metal, Vector3(14,0,0)) # grip
	_peca(raiz, Vector3(0.038,0.15,0.06), Vector3(0,-0.10,-comp*0.18), metal, Vector3(-10,0,0)) # pente
	_peca(raiz, Vector3(0.04,0.07,0.2), Vector3(0,-0.01,0.16), Color(0.16,0.13,0.11)) # coronha
	_peca(raiz, Vector3(0.012,0.045,0.012), Vector3(0,0.06,-comp*0.8), det) # mira frontal
	if idx == 4:
		_peca(raiz, Vector3(0.035,0.045,0.14), Vector3(0,0.075,-comp*0.22), metal) # luneta/red dot
		_peca(raiz, Vector3(0.05,0.012,0.3), Vector3(0,0.045,-comp*0.3), det) # trilho
	else:
		_peca(raiz, Vector3(0.055,0.06,0.2), Vector3(0,-0.035,-comp*0.5), Color(0.32,0.2,0.12)) # bomba shotgun
	return raiz

func _faca() -> Node3D:
	var raiz := Node3D.new()
	var lamina := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = Vector3(0.014, 0.055, 0.30)
	bm.material = _mat(Color(0.15, 0.17, 0.21), 0.42, 0.35)
	lamina.mesh = bm
	lamina.position = Vector3(0, 0.01, -0.165)
	lamina.rotation_degrees = Vector3(-6, 0, 0)
	raiz.add_child(lamina)
	var ponta := MeshInstance3D.new()
	var pm := PrismMesh.new()
	pm.size = Vector3(0.012, 0.055, 0.09)
	pm.material = bm.material
	ponta.mesh = pm
	ponta.position = Vector3(0, 0.026, -0.335)
	ponta.rotation_degrees = Vector3(90, 0, 0)
	raiz.add_child(ponta)
	var cabo := MeshInstance3D.new()
	var cm := CylinderMesh.new()
	cm.top_radius = 0.021; cm.bottom_radius = 0.024; cm.height = 0.13
	cm.material = _mat(Color(0.08, 0.08, 0.1), 0.7)
	cabo.mesh = cm
	cabo.position = Vector3(0, -0.005, 0.015)
	cabo.rotation_degrees = Vector3(78, 0, 0)
	raiz.add_child(cabo)
	var guarda := MeshInstance3D.new()
	var gm := BoxMesh.new()
	gm.size = Vector3(0.09, 0.015, 0.03)
	gm.material = _mat(Color(0.22, 0.23, 0.27), 0.45, 0.2)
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
		_tingir(b, [Color(0.82,0.9,1.0), Color(1.0,0.88,0.78), Color(0.84,0.98,0.9), Color(0.92,0.9,1.0)][i % 4])
		lobby_root.add_child(b)
	var neon := Label3D.new()
	neon.text = "NEXUS STRIKE"
	neon.font_size = 200
	neon.modulate = Color(1, 0.5, 0.12)
	neon.outline_size = 20
	neon.position = Vector3(0.6, 5.6, 31.2)
	lobby_root.add_child(neon)
	# Operador animado grande, perto da camera, arma na mao (sem T-pose)
	operador = _glb("res://assets/bot-animado2.glb", 1.5)
	operador.position = Vector3(0.6, 0.24, 37.2)
	operador.rotation.y = -0.35
	lobby_root.add_child(operador)
	var anim_op := _achar_anim(operador)
	if anim_op:
		for clip in ["apontar", "parado", "idle"]:
			if anim_op.has_animation(clip):
				anim_op.get_animation(clip).loop_mode = Animation.LOOP_LINEAR
				anim_op.play(clip)
				break
	_atualizar_arma_lobby()
	_box(lobby_root, Vector3(0.6, 0.12, 37.2), Vector3(4.2, 0.24, 4.2), Color(0.08,0.11,0.18), false, 0.35)
	var foco := SpotLight3D.new()
	foco.position = Vector3(0.6, 6.5, 40.5)
	foco.rotation_degrees = Vector3(-48, 180, 0)
	foco.light_energy = 2.2
	foco.light_color = Color(1, 0.85, 0.7)
	foco.spot_range = 14.0
	lobby_root.add_child(foco)

func _atualizar_arma_lobby() -> void:
	# Operador de frente p/ a camera (+Z local). Boca da arma apontando p/ frente e
	# esquerda do operador (perfil visivel, nao enterrada no peito nem p/ tras):
	# direcao local da boca (-0.75, 0, 0.66). SMG boca +X -> rot_y -139; AWP/pistola
	# boca -X -> rot_y 41; faca lamina -Z -> rot_y 131. Centro = grip - dir*0.55*esc.
	if arma_lobby:
		arma_lobby.queue_free()
	var w = WEAPONS[arma_idx]
	var dir_boca := Vector3(-0.75, 0, 0.66).normalized()
	var grip := Vector3(0.22, 1.04, 0.28)
	if w.file == "":
		arma_lobby = _faca() if w.tipo == "melee" else _arma_procedural(arma_idx)
		arma_lobby.scale = Vector3.ONE * (1.9 if w.tipo == "melee" else 1.35)
		arma_lobby.rotation_degrees = Vector3(0, 131, 0)
		arma_lobby.position = grip - dir_boca * 0.1
	else:
		var esc_local: float = w.escala * 0.95 # operador escala 1.5: arma visivel na vitrine
		arma_lobby = _glb(w.file, esc_local)
		arma_lobby.rotation_degrees = Vector3(0, -139.0 if w.rot_y > 0.0 else 41.0, 0)
		arma_lobby.position = grip - dir_boca * (0.55 * esc_local) + Vector3(0, 0.05, 0)
	operador.add_child(arma_lobby)

func _carregar_prefs() -> void:
	var cfg := ConfigFile.new()
	if cfg.load("user://nexus_prefs.cfg") == OK:
		sens_idx = int(cfg.get_value("jogo", "sens", 1))
		recompensa_total = int(cfg.get_value("jogo", "recompensa", 0))
		qualidade = int(cfg.get_value("jogo", "qualidade", 1))
		skin_idx = int(cfg.get_value("jogo", "skin", 0))
		for id in ["fogo","ads","pulo","recarga","arma","pausa"]:
			hud_offsets[id] = cfg.get_value("hud", id, Vector2.ZERO)
		for k in stats.keys():
			stats[k] = int(cfg.get_value("stats", k, 0))
		melhor_modo = str(cfg.get_value("stats", "melhor_modo", "-"))
		sens_fina = float(cfg.get_value("jogo", "sens_fina", 1.0))
		volume_som = float(cfg.get_value("jogo", "volume", 0.8))
		mira_cor_idx = int(cfg.get_value("jogo", "mira_cor", 0))
		botoes_esc = float(cfg.get_value("jogo", "botoes_esc", 1.0))
		dia_recompensa = str(cfg.get_value("jogo", "dia_recompensa", ""))
		var hist := str(cfg.get_value("stats", "historico", ""))
		historico = hist.split("|", false) if hist != "" else []

func _salvar_prefs() -> void:
	var cfg := ConfigFile.new()
	cfg.set_value("jogo", "sens", sens_idx)
	cfg.set_value("jogo", "recompensa", recompensa_total)
	cfg.set_value("jogo", "qualidade", qualidade)
	cfg.set_value("jogo", "skin", skin_idx)
	cfg.set_value("jogo", "sens_fina", sens_fina)
	cfg.set_value("jogo", "volume", volume_som)
	cfg.set_value("jogo", "mira_cor", mira_cor_idx)
	cfg.set_value("jogo", "botoes_esc", botoes_esc)
	cfg.set_value("jogo", "dia_recompensa", dia_recompensa)
	for id in hud_offsets:
		cfg.set_value("hud", id, hud_offsets[id])
	for k in stats.keys():
		cfg.set_value("stats", k, stats[k])
	cfg.set_value("stats", "melhor_modo", melhor_modo)
	cfg.set_value("stats", "historico", "|".join(historico))
	cfg.save("user://nexus_prefs.cfg")

func _hud_rect(id: String, padrao: Rect2) -> Rect2:
	var off: Vector2 = hud_offsets.get(id, Vector2.ZERO)
	var s := _vp()
	var r := Rect2(padrao.position + off, padrao.size)
	r.position.x = clamp(r.position.x, 8.0, max(8.0, s.x - r.size.x - 8.0))
	r.position.y = clamp(r.position.y, 8.0, max(8.0, s.y - r.size.y - 8.0))
	return r

func _aplicar_qualidade() -> void:
	if sol_ref:
		sol_ref.shadow_enabled = qualidade > 0
		sol_ref.directional_shadow_max_distance = [0.0, 90.0, 120.0][qualidade]
	get_viewport().scaling_3d_scale = [0.75, 0.85, 1.0][qualidade]

func _aplicar_skin() -> void:
	# CAUSA DO BRANCO (373): _tingir trocava albedo_color de TODA superficie;
	# arma procedural/faca nao tem textura, entao virava branca. Skin so tinge
	# GLB texturizado (multiplica a textura); procedural mantem a cor propria.
	var cores_skin := [Color(0.52,0.56,0.62), Color(0.95,0.75,0.45), Color(0.45,1.0,0.85), Color(1.0,0.82,0.3)]
	if arma_node and WEAPONS[arma_idx].file != "":
		_tingir(arma_node, cores_skin[skin_idx])
	if arma_lobby and WEAPONS[arma_idx].file != "":
		_tingir(arma_lobby, cores_skin[skin_idx])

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
	# Operador ilustrativo 2D do lobby (arte propria gerada p/ o Nexus, recorte
	# 1600px WebP), separado do modelo jogavel/bots: visual alto, custo baixo.
	lobby_bg = ColorRect.new()
	lobby_bg.color = Color(0.04,0.08,0.16)
	lobby_bg.set_anchors_preset(Control.PRESET_FULL_RECT)
	lobby_bg.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui.add_child(lobby_bg)
	lobby_fundo_cover = TextureRect.new()
	lobby_fundo_cover.texture = load("res://assets/lobby-operador.webp")
	lobby_fundo_cover.set_anchors_preset(Control.PRESET_FULL_RECT)
	lobby_fundo_cover.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	lobby_fundo_cover.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
	lobby_fundo_cover.modulate = Color(0.30, 0.36, 0.50, 1)
	lobby_fundo_cover.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui.add_child(lobby_fundo_cover)
	lobby_fundo = TextureRect.new()
	lobby_fundo.texture = load("res://assets/lobby-operador.webp")
	lobby_fundo.set_anchors_preset(Control.PRESET_FULL_RECT)
	lobby_fundo.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	# CENTERED: operador inteiro com cabeca (COVERED cortava o topo no print 370).
	lobby_fundo.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	lobby_fundo.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui.add_child(lobby_fundo)
	scope_rect = ColorRect.new()
	scope_rect.color = Color(0, 0, 0, 0.38)
	scope_rect.set_anchors_preset(Control.PRESET_FULL_RECT)
	scope_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	scope_rect.visible = false
	ui.add_child(scope_rect)
	flash_rect = ColorRect.new()
	flash_rect.color = Color(1, 1, 1, 0)
	flash_rect.set_anchors_preset(Control.PRESET_FULL_RECT)
	flash_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui.add_child(flash_rect)
	dano_rect = ColorRect.new()
	dano_rect.color = Color(0.85, 0.08, 0.05, 0)
	dano_rect.set_anchors_preset(Control.PRESET_FULL_RECT)
	dano_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui.add_child(dano_rect)
	lbl_titulo = _label("", 68, Color(1,0.48,0.1))
	lbl_info = _label("", 32)
	lbl_hud = _label("", 46)
	lbl_msg = _label("", 44, Color(1,0.85,0.3))
	lbl_mira = _label("+", 44, Color(0.4,1,0.6))
	lbl_mira.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	lbl_chat = _label("", 30, Color(1, 1, 1, 0.92))
	lbl_feed = _label("", 28, Color(1,0.9,0.7))
	lbl_mapa = _label("", 24, Color(0.75,0.95,1,0.9))
	lbl_moedas = _label("", 32, Color(1,0.85,0.35))
	painel_rect = Panel.new()
	var psb := StyleBoxFlat.new()
	psb.bg_color = Color(0.05,0.09,0.18,0.96)
	psb.set_corner_radius_all(28)
	psb.border_color = Color(1,0.55,0.15)
	psb.set_border_width_all(3)
	painel_rect.add_theme_stylebox_override("panel", psb)
	painel_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	painel_rect.visible = false
	ui.add_child(painel_rect)
	avatar_rect = TextureRect.new()
	avatar_rect.texture = load("res://assets/lobby-operador.webp")
	avatar_rect.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	avatar_rect.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	avatar_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	avatar_rect.visible = false
	ui.add_child(avatar_rect)
	lbl_painel = _label("", 52, Color(1,0.55,0.15))
	lbl_painel_corpo = _label("", 34)
	minimapa = Panel.new()
	var msb := StyleBoxFlat.new()
	msb.bg_color = Color(0.04,0.10,0.16,0.78)
	msb.set_corner_radius_all(18)
	msb.border_color = Color(0.5,0.85,1,0.8)
	msb.set_border_width_all(2)
	minimapa.add_theme_stylebox_override("panel", msb)
	minimapa.mouse_filter = Control.MOUSE_FILTER_IGNORE
	minimapa.visible = false
	ui.add_child(minimapa)
	for i in 5:
		var zona := ColorRect.new()
		zona.mouse_filter = Control.MOUSE_FILTER_IGNORE
		zona.visible = false
		ui.add_child(zona)
		minimapa_zonas.append(zona)
	for i in 14:
		var dot := ColorRect.new()
		dot.size = Vector2(12,12)
		dot.mouse_filter = Control.MOUSE_FILTER_IGNORE
		dot.visible = false
		ui.add_child(dot)
		minimapa_dots.append(dot)
	barra_vida_bg = ColorRect.new()
	barra_vida_bg.color = Color(0,0,0,0.55)
	barra_vida_bg.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui.add_child(barra_vida_bg)
	barra_vida = ColorRect.new()
	barra_vida.color = Color(0.25,0.9,0.4,0.95)
	barra_vida.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui.add_child(barra_vida)
	joy_base = _label("○", 150, Color(1, 1, 1, 0.55))
	joy_base.size = Vector2(170, 170)
	joy_base.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	joy_base.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	joy_base.visible = false
	joy_knob = _label("●", 62, Color(1, 1, 1, 0.8))
	joy_knob.size = Vector2(80, 80)
	joy_knob.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	joy_knob.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	joy_knob.visible = false

func _set_text(l: Label, txt: String) -> void:
	# Evita re-layout de Label a cada frame com o mesmo texto.
	if _ui_cache.get(l, "") != txt:
		_ui_cache[l] = txt
		l.text = txt

func _safe() -> Rect2:
	# Safe area (notch/Dynamic Island) convertida p/ coordenadas do viewport.
	var vp := _vp()
	var win := Vector2(DisplayServer.window_get_size())
	if win.x <= 0.0 or win.y <= 0.0:
		return Rect2(Vector2.ZERO, vp)
	var area := DisplayServer.get_display_safe_area()
	var esc := Vector2(vp.x / win.x, vp.y / win.y)
	return Rect2(Vector2(area.position) * esc, Vector2(area.size) * esc)

func _vp() -> Vector2:
	return get_viewport().get_visible_rect().size

func _desenhar_botoes() -> void:
	# Botoes sao Labels posicionados; hit-test proprio multi-touch.
	for b in botoes_lobby + botoes_hud:
		if is_instance_valid(b.label): b.label.queue_free()
	botoes_lobby.clear()
	botoes_hud.clear()
	var s := _vp()
	var safe := _safe()
	if estado == "lobby":
		var modo_nome: String = {"mata":"MATA-MATA","defesa":"DEFESA","treino":"TREINO"}[modo]
		# Layout inspirado em lobby mobile: operador centro, JOGAR grande embaixo
		# a direita, modo compacto acima dele, navegacao inferior limpa, sem lista.
		_botao(botoes_lobby, Rect2(safe.end.x - 470, safe.end.y - 300, 430, 170), "JOGAR", "jogar", Color(0.85,0.42,0.08,0.97))
		_botao(botoes_lobby, Rect2(safe.end.x - 470, safe.end.y - 420, 430, 100), "MODO: " + modo_nome, "modo", Color(0.08,0.14,0.28,0.92))
		_botao(botoes_lobby, Rect2(safe.position.x + 36, safe.position.y + 118, 430, 84), "junior9yz  Nv. " + str(_nivel()), "perfil", Color(0.06,0.1,0.2,0.88))
		var nav := [["⌂ INICIO","inicio"],["◎ ARMAS","armas"],["★ SKIN","skin_tela"],["✎ EDITOR","editor"],["⚙ CONFIG","config"]]
		var nav_w: float = min(340.0, (safe.size.x - 80.0) / 5.0)
		for i in nav.size():
			_botao(botoes_lobby, Rect2(safe.position.x + 40 + i * nav_w, safe.end.y - 120, nav_w - 12, 92), nav[i][0], nav[i][1], Color(0.06,0.1,0.2,0.9))
		var hoje := Time.get_date_string_from_system()
		if dia_recompensa != hoje:
			_botao(botoes_lobby, Rect2(safe.position.x + 36, safe.position.y + 300, 430, 84), "🎁 RECOMPENSA DIARIA +100", "diaria", Color(0.55,0.32,0.06,0.95))
	elif estado == "partida" or estado == "editor":

		var rx := safe.end.x - 24.0
		var by := safe.end.y - 24.0
		var be := botoes_esc
		_botao(botoes_hud, _hud_rect("fogo", Rect2(rx - 230*be, by - 230*be, 230*be, 230*be)), "●\nFOGO", "fogo", Color(0.75,0.18,0.1,0.55))
		_botao(botoes_hud, _hud_rect("ads", Rect2(rx - 480, by - 205, 175, 175)), "◎\nMIRA", "ads", Color(0.1,0.28,0.55,0.55))
		_botao(botoes_hud, _hud_rect("pulo", Rect2(rx - 260, by - 455, 155, 155)), "▲\nPULO", "pulo", Color(0.18,0.45,0.28,0.55))
		_botao(botoes_hud, _hud_rect("recarga", Rect2(rx - 480, by - 425, 175, 140)), "⟳\nRECARGA", "recarga", Color(0.45,0.36,0.12,0.55))
		_botao(botoes_hud, _hud_rect("arma", Rect2(rx - 215, safe.position.y + 24, 215, 120)), "TROCAR\nARMA", "arma", Color(0.1,0.14,0.28,0.85))
		_botao(botoes_hud, _hud_rect("pausa", Rect2(safe.position.x + 24, safe.position.y + 24, 150, 120)), "❚❚", "pausa", Color(0.1,0.14,0.28,0.85))
		if estado == "editor":
			_botao(botoes_lobby, Rect2(s.x/2 - 470, safe.position.y + 24, 300, 110), "SALVAR", "editor_salvar", Color(0.1,0.4,0.2,0.95))
			_botao(botoes_lobby, Rect2(s.x/2 - 150, safe.position.y + 24, 300, 110), "RESETAR", "editor_reset", Color(0.45,0.3,0.1,0.95))
			_botao(botoes_lobby, Rect2(s.x/2 + 170, safe.position.y + 24, 300, 110), "VOLTAR", "editor_voltar", Color(0.08,0.14,0.28,0.95))
	elif estado == "painel":
		var pw: float = min(1500.0, safe.size.x - 160.0)
		var ph: float = min(760.0, safe.size.y - 120.0)
		var px: float = s.x/2 - pw/2
		var py: float = s.y/2 - ph/2
		_botao(botoes_lobby, Rect2(px + 36, py + ph - 118, 300, 86), "← VOLTAR", "painel_voltar", Color(0.08,0.14,0.28,0.95))
		if painel_tipo == "perfil":
			_botao(botoes_lobby, Rect2(px + pw - 520, py + ph - 118, 484, 86), "Instagram @junior9yz", "instagram", Color(0.16,0.1,0.24,0.9))
		elif painel_tipo == "armas":
			for i in WEAPONS.size():
				var w = WEAPONS[i]
				var sel := "  ● EQUIPADA" if i == arma_idx else ""
				_botao(botoes_lobby, Rect2(px + pw/2 - 40, py + 132 + i * 80, pw/2 - 60, 70), w.nome + sel, "equipar_" + str(i), Color(0.1,0.3,0.18,0.95) if i == arma_idx else Color(0.08,0.14,0.28,0.92))
		elif painel_tipo == "config":
			var linhas_cfg := [["GRAFICOS: " + ["LEVE","EQUILIBRADA","ALTA"][qualidade], "cfg_qualidade"],
				["SENSIBILIDADE: " + ["BAIXA","NORMAL","ALTA"][sens_idx] + "  x" + str(snapped(sens_fina, 0.05)), "cfg_sens"],
				["SOM: " + str(int(volume_som * 100)) + "%", "cfg_som"],
				["MIRA: " + ["VERDE","LARANJA","AZUL","BRANCA"][mira_cor_idx], "cfg_mira"],
				["BOTOES: " + str(int(botoes_esc * 100)) + "%", "cfg_botoes"],
				["VIBRACAO: DESLIGADA", "cfg_vibra"]]
			for i in linhas_cfg.size():
				_botao(botoes_lobby, Rect2(px + pw/2 - 40, py + 132 + i * 92, pw/2 - 60, 80), linhas_cfg[i][0], linhas_cfg[i][1], Color(0.08,0.14,0.28,0.92))
		elif painel_tipo == "skin":
			var nomes_skin := ["PADRAO","BRONZE","NEON","OURO"]
			var custos_skin := [0, 50, 150, 300]
			for i in 4:
				var sel2 := "  ● EM USO" if i == skin_idx else ("  (" + str(custos_skin[i]) + " moedas)" if recompensa_total < custos_skin[i] else "")
				_botao(botoes_lobby, Rect2(px + pw/2 - 40, py + 150 + i * 118, pw/2 - 60, 98), "SKIN " + nomes_skin[i] + sel2, "skin_" + str(i), Color(0.1,0.3,0.18,0.95) if i == skin_idx else Color(0.08,0.14,0.28,0.92))
	elif estado == "pausa":
		_botao(botoes_lobby, Rect2(s.x/2 - 320, s.y/2 - 40, 640, 130), "▶ CONTINUAR", "continuar", Color(0.1,0.32,0.18,0.95))
		_botao(botoes_lobby, Rect2(s.x/2 - 320, s.y/2 + 120, 640, 130), "EDITOR DE HUD", "editor", Color(0.2,0.2,0.4,0.95))
		_botao(botoes_lobby, Rect2(s.x/2 - 320, s.y/2 + 270, 640, 130), "SAIR P/ LOBBY", "lobby", Color(0.08,0.14,0.28,0.95))
	elif estado == "fim":
		_botao(botoes_lobby, Rect2(s.x/2-320, s.y/2+120, 640, 130), "VOLTAR AO LOBBY", "lobby", Color(0.08,0.14,0.28,0.95))

func _botao(lista: Array, r: Rect2, txt: String, id: String, cor: Color) -> void:
	var l := _label(txt, 34 if txt.length() > 6 else 40)
	l.position = r.position
	l.size = r.size
	l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	l.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	var sb := StyleBoxFlat.new()
	sb.bg_color = cor
	var raio := int(min(r.size.x, r.size.y) / 2.0) if r.size.x > 120.0 and abs(r.size.x - r.size.y) < 60.0 else 24
	sb.corner_radius_top_left = raio; sb.corner_radius_top_right = raio
	sb.corner_radius_bottom_left = raio; sb.corner_radius_bottom_right = raio
	sb.border_color = Color(1,0.55,0.15)
	sb.set_border_width_all(3)
	l.add_theme_stylebox_override("normal", sb)
	lista.append({"rect":r, "id":id, "label":l})

func _limpar_toques() -> void:
	toques.clear()
	joy_vec = Vector2.ZERO
	joy_ativo = false
	atirando = false

func _mostrar_lobby() -> void:
	estado = "lobby"
	_limpar_toques()
	ads = false
	lobby_root.visible = false
	if lobby_fundo: lobby_fundo.visible = true
	if lobby_fundo_cover: lobby_fundo_cover.visible = true
	if lobby_bg: lobby_bg.visible = true
	if painel_rect: painel_rect.visible = false
	if avatar_rect: avatar_rect.visible = false
	viewmodel.visible = false
	player.position = Vector3(-2.2, 1.1, 42)
	player.velocity = Vector3.ZERO
	yaw = 0.18; pitch = -0.02
	yaw_alvo = yaw; pitch_alvo = pitch
	_limpar_bots()
	_desenhar_botoes()

func _nivel() -> int:
	return 1 + int((stats.abates * 10 + stats.vitorias * 50 + recompensa_total) / 200)

func _xp_pct() -> float:
	return float((stats.abates * 10 + stats.vitorias * 50 + recompensa_total) % 200) / 200.0

func _abrir_painel(tipo: String) -> void:
	_sfx("clique", 0.6)
	painel_tipo = tipo
	estado = "painel"
	_limpar_toques()
	_desenhar_botoes()

func _iniciar(m: String) -> void:
	modo = m
	estado = "partida"
	_limpar_toques()
	ads = false
	recarregando = 0.0
	tiro_cd = 0.0
	recoil = 0.0
	kick = 0.0
	dano_flash = 0.0
	lobby_root.visible = false
	if lobby_fundo: lobby_fundo.visible = false
	if lobby_fundo_cover: lobby_fundo_cover.visible = false
	if lobby_bg: lobby_bg.visible = false
	if painel_rect: painel_rect.visible = false
	if avatar_rect: avatar_rect.visible = false
	viewmodel.visible = true
	vida = 100; pontos = 0; mortes = 0; onda = 1; tempo = 0
	player.position = Vector3(0, 1.1, 42)
	player.velocity = Vector3.ZERO
	yaw = 0; pitch = 0
	yaw_alvo = 0; pitch_alvo = 0
	vel_suave = Vector2.ZERO
	municoes = [32, 5, 12, 0, 25, 6, 3]
	reservas = [128, 25, 60, 0, 100, 36, 6]
	fase = "aquecimento"
	fase_t = 2.0
	round_atual = 1
	rounds_vencidos = 0
	ultimo_tiro_t = -99.0
	for g in granadas:
		if is_instance_valid(g.node): g.node.queue_free()
	granadas.clear()
	troca_pendente = -1
	killfeed.clear()
	for bar in barris:
		bar.vivo = true
		bar.node.visible = true
	_aplicar_arma(arma_idx)
	_limpar_bots()
	var n := 5 if modo == "mata" else (4 if modo == "defesa" else 6)
	for i in n: _spawn_bot()
	msg = "AQUECIMENTO: prepare-se..."
	msg_t = 2.0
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

func _spawn_pos_bot() -> Vector3:
	for tentativa in 14:
		var pos: Vector3
		if modo == "treino":
			pos = Vector3(rng.randf_range(-18, 18), 0, rng.randf_range(8, 26))
		else:
			var ang := rng.randf_range(0, TAU)
			var dist := rng.randf_range(15, 25)
			pos = Vector3(sin(ang) * dist, 0, -abs(cos(ang)) * dist - 2)
		if _pos_livre(pos, 1.2) and pos.distance_to(player.position) > 12.0:
			return pos
	return Vector3(16, 0, -38)

func _bot_clip(b: Dictionary, nome: String) -> void:
	if b.get("clip", "") == nome:
		return
	b["clip"] = nome
	if b.anim and b.anim.has_animation(nome):
		b.anim.get_animation(nome).loop_mode = Animation.LOOP_LINEAR
		b.anim.play(nome)

func _spawn_bot() -> void:
	var node := Node3D.new()
	var corpo := _glb("res://assets/bot-animado.glb" if bots.size() % 2 == 0 else "res://assets/bot-animado2.glb", 1.0)
	corpo.position.y = 0
	corpo.rotation.y = PI
	node.add_child(corpo)
	var anim := _achar_anim(corpo)
	# SMG boca +X; node encara o jogador com -Z, logo rot_y 90 aponta p/ o jogador.
	# Escala 0.34 = 0.65m de comprimento (antes 0.4 = 0.76m, grande p/ o corpo de 1.82m).
	var arma := _glb("res://assets/smg.glb", 0.40)
	arma.position = Vector3(0.16, 1.30, -0.44)
	arma.rotation_degrees = Vector3(0, 90, 0)
	node.add_child(arma)
	node.position = _spawn_pos_bot()
	add_child(node)
	var vel := rng.randf_range(2.6, 3.8)
	if modo == "defesa":
		vel += 0.22 * float(onda - 1)
	var papel: String = str(["assalto","flanco","suporte"][bots.size() % 3])
	if papel == "flanco": vel *= 1.18
	if papel == "suporte": vel *= 0.88
	var nomes_bot := ["Vex","Kobra","Tigre","Raven","Bolt","Sombra"]
	var nome_bot: String = nomes_bot[bots.size() % nomes_bot.size()]
	# Macacao laranja da textura vira operador escuro (373: boneco laranja).
	_tingir(corpo, [Color(0.16,0.24,0.4), Color(0.16,0.3,0.24), Color(0.28,0.27,0.22), Color(0.2,0.2,0.34), Color(0.3,0.22,0.18), Color(0.16,0.26,0.3)][bots.size() % 6])
	var tag := Label3D.new()
	tag.text = nome_bot
	tag.font_size = 56
	tag.modulate = Color(1, 0.45, 0.3)
	tag.outline_size = 12
	tag.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	tag.position = Vector3(0, 2.15, 0)
	node.add_child(tag)
	var b := {"node":node, "corpo":corpo, "anim":anim, "arma":arma, "papel":papel, "nome":nome_bot, "alerta":0.0, "granada_cd":rng.randf_range(6.0, 11.0), "vida":130.0 if papel == "suporte" else 100.0, "cd":rng.randf_range(1.2,2.2), "rajada":0, "strafe_t":rng.randf_range(1.4,2.6), "strafe_dir":1.0 if rng.randf() < 0.5 else -1.0, "morto":0.0, "vel":vel, "fase":rng.randf_range(0,TAU), "flinch":0.0, "tiro_anim":0.0, "clip":""}
	bots.append(b)
	_bot_clip(b, "parado" if modo == "treino" else "correr")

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
	elif event is InputEventKey and estado == "partida":
		if event.pressed and not event.echo:
			match event.keycode:
				KEY_R: _recarregar()
				KEY_SPACE:
					if player.is_on_floor():
						player.velocity.y = 6.2
						_sfx("pulo", 0.5)
				KEY_1: _trocar_arma(0)
				KEY_2: _trocar_arma(1)
				KEY_3: _trocar_arma(2)
				KEY_4: _trocar_arma(3)
				KEY_5: _trocar_arma(4)
				KEY_6: _trocar_arma(5)
				KEY_7: _trocar_arma(6)
				KEY_ESCAPE: _pausar()
				KEY_F: atirando = true
		elif not event.pressed and event.keycode == KEY_F:
			atirando = false
	elif event is InputEventKey and event.pressed and not event.echo and estado == "pausa" and event.keycode == KEY_ESCAPE:
		_continuar()

func _toque_down(idx: int, pos: Vector2) -> void:
	if estado == "editor":
		for b in botoes_lobby:
			if b.rect.grow(14).has_point(pos):
				toques[idx] = {"pos":pos, "tipo":"botao", "id":b.id}
				_acao(b.id, true)
				return
		for b in botoes_hud:
			if b.rect.grow(14).has_point(pos):
				editor_arrastando = b.id
				editor_offset_toque = pos - b.rect.position
				toques[idx] = {"pos":pos, "tipo":"editor", "id":b.id}
				return
		return
	var lista := botoes_lobby if estado != "partida" else botoes_hud
	for b in lista:
		if b.rect.grow(14).has_point(pos):
			toques[idx] = {"pos":pos, "tipo":"botao", "id":b.id}
			_acao(b.id, true)
			return
	if estado == "partida":
		if pos.x < _vp().x * 0.42:
			joy_centro = pos
			joy_ativo = true
			joy_vec = Vector2.ZERO
			toques[idx] = {"pos":pos, "tipo":"joy"}
		else:
			toques[idx] = {"pos":pos, "tipo":"olhar"}

func _toque_up(idx: int) -> void:
	if toques.has(idx):
		var t = toques[idx]
		if t.tipo == "botao": _acao(t.id, false)
		if t.tipo == "joy":
			joy_vec = Vector2.ZERO
			joy_ativo = false
		toques.erase(idx)

func _toque_drag(idx: int, pos: Vector2, rel: Vector2) -> void:
	if not toques.has(idx): return
	var t = toques[idx]
	t.pos = pos
	if t.tipo == "editor":
		# Arrasta o botao: offset salvo relativo ao padrao, clamp na tela.
		var padrao := _hud_rect(t.id, Rect2(Vector2.ZERO, Vector2(10,10)))
		var atual: Vector2 = hud_offsets.get(t.id, Vector2.ZERO)
		hud_offsets[t.id] = atual + rel
		_desenhar_botoes()
	elif t.tipo == "joy":
		joy_vec = ((pos - joy_centro) / 130.0).limit_length(1.0)
	elif t.tipo == "olhar":
		var mult_sens: float = [0.72, 1.0, 1.35][sens_idx]
		var zoom_ratio: float = WEAPONS[arma_idx].zoom / 75.0 if ads else 1.0
		var sens := 0.0038 * mult_sens * sens_fina * zoom_ratio
		yaw_alvo -= rel.x * sens
		pitch_alvo = clamp(pitch_alvo - rel.y * sens, -1.35, 1.35)

func _pausar() -> void:
	if estado != "partida":
		return
	estado = "pausa"
	_limpar_toques()
	_sfx("clique", 0.5)
	_desenhar_botoes()

func _continuar() -> void:
	if estado != "pausa":
		return
	estado = "partida"
	_limpar_toques()
	_sfx("clique", 0.5)
	_desenhar_botoes()

func _acao(id: String, down: bool) -> void:
	if estado == "lobby" and down:
		if id == "jogar":
			_sfx("clique", 0.7)
			_iniciar(modo)
		elif id == "modo":
			_sfx("clique", 0.6)
			modo = {"mata":"defesa","defesa":"treino","treino":"mata"}[modo]
			_desenhar_botoes()
		elif id == "inicio":
			_sfx("clique", 0.5)
			_desenhar_botoes()
		elif id in ["mata","defesa","treino"]:
			_sfx("clique", 0.6)
			_iniciar(id)
		elif id == "arma":
			_sfx("troca", 0.6)
			_aplicar_arma((arma_idx + 1) % WEAPONS.size())
			_atualizar_arma_lobby()
			_desenhar_botoes()
		elif id == "sens":
			_sfx("clique", 0.6)
			sens_idx = (sens_idx + 1) % 3
			_salvar_prefs()
			_desenhar_botoes()
		elif id == "qualidade":
			qualidade = (qualidade + 1) % 3
			_aplicar_qualidade()
			_salvar_prefs()
			_sfx("clique", 0.6)
			_desenhar_botoes()
		elif id == "skin":
			var prox: int = (skin_idx + 1) % 4
			var custo: int = [0, 50, 150, 300][prox]
			if recompensa_total >= custo:
				skin_idx = prox
				_aplicar_skin()
				_salvar_prefs()
			else:
				msg = "Skin bloqueada: precisa recompensa " + str(custo) + " (voce tem " + str(recompensa_total) + ")"
				msg_t = 2.5
			_sfx("clique", 0.6)
			_desenhar_botoes()
		elif id == "editor":
			_sfx("clique", 0.6)
			estado = "editor"
			if lobby_fundo: lobby_fundo.visible = false
			if lobby_fundo_cover: lobby_fundo_cover.visible = false
			if lobby_bg: lobby_bg.visible = false
			_limpar_toques()
			_desenhar_botoes()
		elif id == "perfil":
			_abrir_painel("perfil")
		elif id == "armas":
			_abrir_painel("armas")
		elif id == "skin_tela":
			_abrir_painel("skin")
		elif id == "config":
			_abrir_painel("config")
		elif id == "diaria":
			dia_recompensa = Time.get_date_string_from_system()
			recompensa_total += 100
			_salvar_prefs()
			_sfx("vitoria", 0.7)
			msg = "RECOMPENSA DIARIA +100 MOEDAS!"; msg_t = 2.5
			_desenhar_botoes()
	elif estado == "painel" and down:
		if id == "painel_voltar":
			_sfx("clique", 0.5)
			_mostrar_lobby()
		elif id == "instagram":
			# Credito pequeno e separado: PERFIL nunca abre o Instagram direto.
			OS.shell_open("https://www.instagram.com/junior9yz/")
		elif id.begins_with("equipar_"):
			_sfx("troca", 0.6)
			_aplicar_arma(int(id.trim_prefix("equipar_")))
			_atualizar_arma_lobby()
			_desenhar_botoes()
		elif id.begins_with("cfg_"):
			_sfx("clique", 0.6)
			match id:
				"cfg_qualidade":
					qualidade = (qualidade + 1) % 3
					_aplicar_qualidade()
				"cfg_sens":
					sens_fina += 0.1
					if sens_fina > 1.45:
						sens_fina = 0.7
						sens_idx = (sens_idx + 1) % 3
				"cfg_som":
					volume_som = 0.2 if volume_som >= 0.95 else volume_som + 0.2
				"cfg_mira":
					mira_cor_idx = (mira_cor_idx + 1) % 4
					_mira_estado = ""
				"cfg_botoes":
					botoes_esc = 0.85 if botoes_esc >= 1.14 else botoes_esc + 0.15
				"cfg_vibra":
					msg = "Vibracao desligada (como voce pediu)"; msg_t = 1.8
			_salvar_prefs()
			_desenhar_botoes()
		elif id.begins_with("skin_"):
			var prox2 := int(id.trim_prefix("skin_"))
			var custo2: int = [0, 50, 150, 300][prox2]
			if recompensa_total >= custo2:
				skin_idx = prox2
				_aplicar_skin()
				_salvar_prefs()
			else:
				msg = "Skin bloqueada: precisa " + str(custo2) + " moedas (voce tem " + str(recompensa_total) + ")"
				msg_t = 2.5
			_sfx("clique", 0.6)
			_desenhar_botoes()
	elif estado == "editor" and down:
		if id == "editor_salvar":
			_salvar_prefs()
			msg = "HUD SALVO!"; msg_t = 1.6
			_mostrar_lobby()
		elif id == "editor_reset":
			hud_offsets.clear()
			_salvar_prefs()
			_desenhar_botoes()
		elif id == "editor_voltar":
			_mostrar_lobby()
	elif estado == "pausa" and down:
		if id == "continuar":
			_continuar()
		elif id == "editor":
			estado = "editor"
			if lobby_fundo: lobby_fundo.visible = false
			if lobby_fundo_cover: lobby_fundo_cover.visible = false
			if lobby_bg: lobby_bg.visible = false
			_limpar_toques()
			_desenhar_botoes()
		elif id == "lobby":
			_mostrar_lobby()
	elif estado == "fim" and down and id == "lobby":
		_mostrar_lobby()
	elif estado == "partida":
		match id:
			"fogo":
				if down and recarregando > 0.0 and municao > 0:
					# Recarga cancelavel: atirar com municao no pente interrompe.
					recarregando = 0.0
					if msg == "RECARREGANDO...": msg_t = 0.0
					_sfx("clique", 0.4)
				atirando = down
			"ads":
				if down:
					ads = not ads
					_sfx("clique", 0.35)
			"pulo":
				if down and player.is_on_floor():
					player.velocity.y = 6.2
					_sfx("pulo", 0.5)
			"recarga": if down: _recarregar()
			"arma":
				if down:
					_sfx("troca", 0.6)
					_trocar_arma((arma_idx + 1) % WEAPONS.size())
			"pausa": if down: _pausar()

func _recarregar() -> void:
	var w = WEAPONS[arma_idx]
	if w.pente <= 0 or recarregando > 0 or municao >= w.pente or reserva <= 0: return
	recarregando = w.recarga
	_sfx("recarga_ini", 0.6)
	msg = "RECARREGANDO..."; msg_t = w.recarga

func _sfx(tipo: String, vol := 0.7, pitch_var := 1.0) -> void:
	if audio_pool.is_empty(): return
	if not sons_cache.has(tipo): sons_cache[tipo] = _gerar_som(tipo)
	var ap: AudioStreamPlayer = audio_pool[audio_idx]
	audio_idx = (audio_idx + 1) % audio_pool.size()
	ap.stream = sons_cache[tipo]
	ap.volume_db = linear_to_db(clamp(vol * volume_som, 0.01, 0.95))
	ap.pitch_scale = pitch_var * rng.randf_range(0.97, 1.03)
	ap.play()

func _gerar_som(tipo: String) -> AudioStreamWAV:
	# Sintese 16-bit normalizada (sem estourar), envelope suave, por tipo.
	var cfg := {"smg":[0.16,190.0,0.75],"awp":[0.42,95.0,0.9],"pistola":[0.20,260.0,0.8],"faca":[0.14,700.0,0.35],"recarga_ini":[0.22,420.0,0.4],"recarga_fim":[0.18,650.0,0.45],"troca":[0.16,520.0,0.35],"hit":[0.07,1250.0,0.35],"headshot":[0.12,1700.0,0.45],"abate":[0.25,880.0,0.45],"vazio":[0.06,900.0,0.3],"passo":[0.09,130.0,0.22],"bot_tiro":[0.18,170.0,0.5],"clique":[0.07,800.0,0.3],"dano":[0.15,220.0,0.4],"pulo":[0.12,300.0,0.25],"vitoria":[0.5,660.0,0.45],"derrota":[0.55,180.0,0.45],"rifle":[0.2,150.0,0.85],"shotgun":[0.34,110.0,0.92],"granada":[0.16,520.0,0.35],"explosao":[0.6,70.0,0.95],"flash":[0.3,1900.0,0.5]}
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

func _dist_raio_segmento(o: Vector3, d: Vector3, comprimento: float, a: Vector3, b: Vector3) -> Array:
	# Menor distancia entre o raio do tiro (o + d*t) e o segmento vertical do bot
	# (a..b). Retorna [distancia, t_no_raio, y_do_ponto_no_segmento].
	var u := d * comprimento
	var v := b - a
	var w := o - a
	var aa := u.dot(u)
	var bb := u.dot(v)
	var cc := v.dot(v)
	var dd := u.dot(w)
	var ee := v.dot(w)
	var den := aa * cc - bb * bb
	var t := 0.0
	var q := 0.0
	if den > 0.000001:
		t = clamp((bb * ee - cc * dd) / den, 0.0, 1.0)
		q = clamp((aa * ee - bb * dd) / den, 0.0, 1.0)
	# Reajusta um parametro com o outro fixo (bordas do segmento).
	q = clamp((ee + bb * t) / max(cc, 0.000001), 0.0, 1.0)
	t = clamp((bb * q - dd) / max(aa, 0.000001), 0.0, 1.0)
	var ponto_raio := o + u * t
	var ponto_seg := a + v * q
	return [ponto_raio.distance_to(ponto_seg), t * comprimento, ponto_seg.y]

func _atirar() -> bool:
	# Retorna true se o tiro saiu (p/ semi-automatica nao consumir o toque durante
	# recarga/troca). Antes dava p/ atirar recarregando e no meio da troca de arma.
	if recarregando > 0.0 or troca_pendente >= 0 or fase == "aquecimento":
		return false
	var w = WEAPONS[arma_idx]
	if w.tipo == "granada":
		if municao <= 0:
			_sfx("vazio", 0.55); _recarregar(); tiro_cd = 0.3; return true
		municao -= 1
		tiro_cd = 60.0 / w.rpm
		swing_t = 0.36
		_sfx("granada", 0.6)
		ultimo_tiro_pos = player.position
		ultimo_tiro_t = tempo
		var gnode := MeshInstance3D.new()
		var gsm := SphereMesh.new()
		gsm.radius = 0.09; gsm.height = 0.18
		gsm.material = _mat(Color(0.2,0.32,0.2), 0.5, 0.3)
		gnode.mesh = gsm
		gnode.position = cam.global_position + -cam.global_transform.basis.z * 0.8
		add_child(gnode)
		granadas.append({"node":gnode, "vel":-cam.global_transform.basis.z * 17.0 + Vector3.UP * 5.5, "t":1.35, "do_jogador":true, "flash":false})
		return true
	if w.tipo == "melee":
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
				_sfx("hit", 0.6)
				if b.vida <= 0: _matar_bot(b, false)
				break
		return true
	if municao <= 0:
		_sfx("vazio", 0.55)
		_recarregar()
		tiro_cd = 0.3
		return true
	municao -= 1
	tiro_cd = 60.0 / w.rpm
	recoil = min(recoil + w.recuo, 0.16)
	kick = min(kick + w.recuo * 1.15, 0.14)
	muzzle.light_energy = 3.0
	_sfx(w.som, 0.85, 0.82 if arma_idx == 1 else 1.0)
	ultimo_tiro_pos = player.position
	ultimo_tiro_t = tempo
	var origem := cam.global_position
	var dir := -cam.global_transform.basis.z
	# Dispersao: hip espalha, ADS fecha (AWP no scope quase zero).
	var disp: float = w.dispersao * (0.25 if ads else 1.0)
	if disp > 0.0:
		dir = (dir + cam.global_transform.basis.x * rng.randf_range(-disp, disp)
			+ cam.global_transform.basis.y * rng.randf_range(-disp, disp)).normalized()
	var query := PhysicsRayQueryParameters3D.create(origem, origem + dir * 160)
	query.exclude = [player.get_rid()]
	var hit := get_world_3d().direct_space_state.intersect_ray(query)
	var dist_parede := 160.0
	if hit: dist_parede = origem.distance_to(hit.position)
	# Hitbox em capsula (segmento 0.25..1.62m, raio 0.44) em vez de esfera de 0.62
	# centrada em 1.15m, que aceitava tiro no pe a 0.53m do centro como acerto.
	var melhor = null
	var melhor_t := 160.0
	var melhor_y := 0.0
	for b in bots:
		if b.morto > 0: continue
		var base: Vector3 = b.node.position
		var r := _dist_raio_segmento(origem, dir, dist_parede, base + Vector3(0, 0.25, 0), base + Vector3(0, 1.62, 0))
		if r[0] < 0.44 and r[1] > 0.8 and r[1] < melhor_t:
			melhor = b
			melhor_t = r[1]
			melhor_y = r[2]
	var fim := origem + dir * (melhor_t if melhor else dist_parede)
	var boca := origem + cam.global_transform.basis.x * 0.18 - cam.global_transform.basis.y * 0.12 + dir * 1.0
	_tracer(boca, fim, Color(1, 0.8, 0.3))
	for bar in barris:
		if bar.vivo and _dist_raio_segmento(origem, dir, dist_parede, bar.pos + Vector3(0,0.1,0), bar.pos + Vector3(0,1.05,0))[0] < 0.5:
			bar.vivo = false
			bar.node.visible = false
			_sfx("awp", 0.9, 0.6)
			muzzle.light_energy = 4.0
			for bb in bots:
				if bb.morto <= 0 and bb.node.position.distance_to(bar.pos) < 6.0:
					bb.vida -= 80.0
					if bb.vida <= 0: _matar_bot(bb, false)
			if player.position.distance_to(bar.pos) < 4.0:
				vida -= 18.0
				dano_flash = 0.4
			killfeed.push_front("Barril explodiu!")
			break
	if melhor:
		var headshot: bool = melhor_y > melhor.node.position.y + 1.42
		# Queda de dano com distancia (AWP nao cai).
		var fator := 1.0
		if arma_idx != 1 and melhor_t > 35.0:
			fator = clamp(1.0 - (melhor_t - 35.0) / 90.0, 0.55, 1.0)
		var balas: int = int(w.get("balas", 1))
		var acertos := balas if melhor_t < 9.0 else (max(1, balas - 3) if melhor_t < 18.0 else 1)
		melhor.vida -= w.dano * acertos * fator * (2.0 if headshot else 1.0)
		melhor.flinch = 0.28
		hitmark = 0.22
		_sfx("headshot" if headshot else "hit", 0.6)
		if melhor.vida <= 0:
			_matar_bot(melhor, headshot)
	return true

func _explodir(pos: Vector3, do_jogador: bool, flash: bool) -> void:
	if flash:
		_sfx("flash", 0.7)
		var d := player.position.distance_to(pos)
		if d < 16.0:
			flash_t = clamp(1.6 - d * 0.07, 0.25, 1.4)
		killfeed.push_front("Flash!")
		return
	_sfx("explosao", 0.9, 0.8)
	muzzle.light_energy = 4.0
	_tracer(pos + Vector3(0,0.2,0), pos + Vector3(0,2.6,0), Color(1,0.55,0.15))
	if do_jogador:
		for b in bots:
			if b.morto <= 0 and b.node.position.distance_to(pos) < 6.5:
				b.vida -= 90.0
				b.flinch = 0.4
				if b.vida <= 0: _matar_bot(b, false)
		if player.position.distance_to(pos) < 3.5:
			vida -= 22.0; dano_flash = 0.45
	else:
		if player.position.distance_to(pos) < 6.0:
			vida -= 26.0; dano_flash = 0.5; _sfx("dano", 0.7)
			if vida <= 0:
				mortes += 1; stats.mortes += 1
				if modo == "defesa": _fim(false)
				else:
					vida = 100; player.position = Vector3(0, 1.6, 42); player.velocity = Vector3.ZERO
					msg = "Voce caiu! Renascendo..."; msg_t = 2.0

func _atualizar_granadas(delta: float) -> void:
	for i in range(granadas.size() - 1, -1, -1):
		var g = granadas[i]
		g.t -= delta
		g.vel.y -= 15.0 * delta
		g.node.position += g.vel * delta
		if g.node.position.y < 0.1:
			g.node.position.y = 0.1
			g.vel.y = abs(g.vel.y) * 0.35
			g.vel.x *= 0.7; g.vel.z *= 0.7
		if g.t <= 0:
			_explodir(g.node.position, g.do_jogador, g.flash)
			g.node.queue_free()
			granadas.remove_at(i)

func _matar_bot(b, headshot: bool) -> void:
	hitmark_abate = 0.38
	_sfx("abate", 0.65)
	b.morto = 2.2
	pontos += 1
	stats.abates += 1
	killfeed.push_front("Voce > " + str(b.get("nome","Bot")) + " (" + str(b.get("papel","")) + ")" + (" HEADSHOT" if headshot else ""))
	if killfeed.size() > 4: killfeed.resize(4)
	msg = "ABATE! +" + str(pontos) + ("  HEADSHOT!" if headshot else "")
	msg_t = 1.6
	if modo == "mata" and pontos >= 4:
		rounds_vencidos += 1
		if round_atual >= 3 or rounds_vencidos >= 2:
			_fim(true)
		else:
			round_atual += 1
			pontos = 0
			vida = 100
			player.position = Vector3(0, 1.1, 42)
			player.velocity = Vector3.ZERO
			fase = "aquecimento"
			fase_t = 3.0
			msg = "ROUND " + str(round_atual) + " - prepare-se!"
			msg_t = 3.0
			for bb in bots:
				bb.vida = 130.0 if bb.get("papel","") == "suporte" else 100.0
				bb.morto = 0.0
				bb.node.position = _spawn_pos_bot()
				bb.corpo.rotation = Vector3(0, PI, 0)
				bb.node.position.y = 0
	if modo == "treino" and pontos >= 12: _fim(true)

func _tracer(a: Vector3, b: Vector3, cor: Color) -> void:
	if _tracer_mat == null:
		_tracer_mat = StandardMaterial3D.new()
		_tracer_mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		_tracer_mat.vertex_color_use_as_albedo = true
	var mi: MeshInstance3D
	var im: ImmediateMesh
	if tracer_pool.is_empty():
		mi = MeshInstance3D.new()
		im = ImmediateMesh.new()
		mi.mesh = im
		mi.material_override = _tracer_mat
		mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		add_child(mi)
	else:
		mi = tracer_pool.pop_back()
		im = mi.mesh
		im.clear_surfaces()
		mi.visible = true
	im.surface_begin(Mesh.PRIMITIVE_LINES)
	im.surface_set_color(cor)
	im.surface_add_vertex(a)
	im.surface_add_vertex(b)
	im.surface_end()
	tracers.append({"node":mi, "t":0.07})

func _fim(venceu: bool) -> void:
	if estado == "fim":
		return
	estado = "fim"
	_limpar_toques()
	ads = false
	_sfx("vitoria" if venceu else "derrota", 0.8)
	var ganho: int = pontos * 10 + (50 if venceu else 0) + (onda * 5 if modo == "defesa" else 0)
	recompensa_total += ganho
	stats.partidas += 1
	if venceu: stats.vitorias += 1
	var nome_modo: String = {"mata":"Mata-mata","defesa":"Defesa","treino":"Treino"}[modo]
	if venceu: melhor_modo = nome_modo
	historico.push_front(nome_modo + "  " + ("VITORIA" if venceu else "Derrota") + "  abates " + str(pontos) + "  mortes " + str(mortes) + "  +" + str(ganho) + " moedas")
	if historico.size() > 5: historico.resize(5)
	_salvar_prefs()
	var mvp := "junior9yz" if venceu else str(bots[0].get("nome","Bot")) if bots.size() > 0 else "Bot"
	msg = ("VITORIA! " if venceu else "DERROTA. ") + "MVP: " + mvp + "  Placar abates " + str(pontos) + " x mortes " + str(mortes) + ("  Rounds " + str(rounds_vencidos) if modo == "mata" else "") + "  +" + str(ganho) + " moedas/XP"
	msg_t = 999
	_desenhar_botoes()

func _process(delta: float) -> void:
	if estado == "pausa":
		_atualizar_ui()
		return
	if msg_t > 0 and msg_t < 900: msg_t -= delta
	if hitmark > 0: hitmark -= delta
	if hitmark_abate > 0: hitmark_abate -= delta
	if dano_flash > 0: dano_flash -= delta
	muzzle.light_energy = max(0.0, muzzle.light_energy - delta * 30)
	for i in range(tracers.size() - 1, -1, -1):
		tracers[i].t -= delta
		if tracers[i].t <= 0:
			tracers[i].node.visible = false
			tracer_pool.append(tracers[i].node)
			tracers.remove_at(i)
	if estado == "editor":
		_atualizar_ui()
		return
	if estado == "lobby" or estado == "painel":
		var tt := Time.get_ticks_msec() / 1000.0
		if lobby_fundo:
			var resp := 1.0 + sin(tt * 1.6) * 0.012
			lobby_fundo.scale = Vector2(resp, resp)
			lobby_fundo.position = Vector2(sin(tt * 0.5) * 14.0, sin(tt * 1.6) * 6.0)
		if lobby_fundo_cover:
			lobby_fundo_cover.position = Vector2(sin(tt * 0.22) * 22.0, 0)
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
	if fase == "aquecimento":
		fase_t -= delta
		if fase_t <= 0:
			fase = "combate"
			msg = {"mata":"ROUND " + str(round_atual) + ": 4 abates vence o round!","defesa":"DEFESA: sobreviva as ondas!","treino":"TREINO: acerte os alvos!"}[modo]
			msg_t = 2.5
			_sfx("vitoria", 0.5, 1.2)
	if flash_t > 0: flash_t -= delta
	if flash_rect: flash_rect.color = Color(1,1,1, clamp(flash_t, 0.0, 0.92))
	_atualizar_granadas(delta)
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
		if _atirar() and not WEAPONS[arma_idx].auto:
			atirando = false
	# Teclado (QA/desktop)
	var kb := Vector2.ZERO
	if Input.is_physical_key_pressed(KEY_A): kb.x -= 1
	if Input.is_physical_key_pressed(KEY_D): kb.x += 1
	if Input.is_physical_key_pressed(KEY_W): kb.y -= 1
	if Input.is_physical_key_pressed(KEY_S): kb.y += 1
	var mv_bruto := joy_vec + kb
	if mv_bruto.length() > 1: mv_bruto = mv_bruto.normalized()
	vel_suave = vel_suave.lerp(mv_bruto, clamp(delta * 11.0, 0.0, 1.0))
	var mv := vel_suave
	var sprint: bool = not ads and joy_vec.length() > 0.92 and joy_vec.y < -0.55
	var vel := 7.9 if sprint else (7.0 if arma_idx == 3 else 6.4)
	if ads:
		vel = 3.1 if arma_idx == 1 else 3.8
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
		pitch_alvo = 0
	passo_t -= delta
	if mv.length() > 0.25 and player.is_on_floor() and passo_t <= 0:
		passo_t = 0.29 if sprint else 0.36
		_sfx("passo", 0.32 if sprint else 0.24, 1.08 if sprint else 0.95)
	player.position.x = clamp(player.position.x, -52, 52)
	player.position.z = clamp(player.position.z, -52, 52)
	yaw = lerpf(yaw, yaw_alvo, clamp(delta * 20.0, 0.0, 1.0))
	pitch = lerpf(pitch, pitch_alvo, clamp(delta * 20.0, 0.0, 1.0))
	player.rotation.y = yaw
	recoil = max(0.0, recoil - delta * (0.16 if arma_idx == 1 else 0.30))
	cam.rotation.x = pitch + recoil
	cam.fov = lerpf(cam.fov, lerpf(75.0, WEAPONS[arma_idx].zoom, ads_t), delta * 10)
	bob += delta * (mv.length() * 9.0)
	ads_t = move_toward(ads_t, 1.0 if ads else 0.0, delta * WEAPONS[arma_idx].ads_vel)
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
	# ADS em y -0.17: topo da arma (SMG +0.155, AWP +0.117, pistola +0.183 rel. ao
	# viewmodel) fica a ~0.02-0.05 abaixo do centro da mira, sem cobrir o alvo.
	var base := Vector3(0.17, -0.18, -0.46).lerp(Vector3(0, -0.135, -0.46), ads_t)
	viewmodel.position = base
	if equip_t > 0: equip_t -= delta
	viewmodel.position.y += -sin(clamp(equip_t / 0.32, 0.0, 1.0) * PI * 0.5) * 0.16 + sin(bob) * 0.014 * mv.length() * (1.0 - ads_t) + sin(tempo * 1.7) * 0.004 - troca_dip - rec_dip
	viewmodel.position.x += cos(bob * 0.5) * 0.01 * mv.length() * (1.0 - ads_t) - swing * 0.22
	viewmodel.position.z += kick - swing * 0.18
	viewmodel.rotation = Vector3(recoil * 2.2 - rec_tilt * 0.6 - swing * 0.9, swing * 0.7, rec_tilt + sin(bob * 0.5) * 0.02 * mv.length())
	var w_atual = WEAPONS[arma_idx]
	maos_node.position = w_atual.maos_pos + Vector3(0, -rec_dip * 0.7, rec_dip * 0.4)
	maos_node.rotation_degrees = Vector3(-8.0 + rec_tilt * 35.0, 0, 0)
	_bots(delta)
	_atualizar_ui()

func _bots(delta: float) -> void:
	var vivos := 0
	var remover: Array = []
	for b in bots.duplicate():
		if b.morto > 0:
			b.morto -= delta
			# Na defesa o corpo conta como "na arena" ate sumir: a proxima onda so
			# entra depois (antes entrava por cima dos corpos caindo).
			if modo == "defesa":
				vivos += 1
			var mp: float = clamp(1.0 - b.morto / 2.2, 0.0, 1.0)
			if b.anim: b.anim.stop()
			b["clip"] = ""
			b.corpo.rotation.x = -mp * 1.45
			b.node.position.y = -mp * 0.25
			b.arma.position.y = lerpf(1.34, 0.22, mp)
			b.arma.rotation_degrees.x = -mp * 65.0
			if b.morto <= 0:
				if modo == "defesa":
					remover.append(b)
				else:
					b.vida = 130.0 if b.get("papel","") == "suporte" else 100.0
					b.flinch = 0.0
					b.tiro_anim = 0.0
					b.cd = rng.randf_range(1.2, 2.2)
					b.rajada = 0
					b.corpo.rotation = Vector3(0, PI, 0)
					b.corpo.position = Vector3.ZERO
					b.arma.position = Vector3(0.10, 1.32, -0.32)
					b.arma.rotation_degrees = Vector3(0, 90, 0)
					b.node.position = _spawn_pos_bot()
					_bot_clip(b, "parado" if modo == "treino" else "correr")
			continue
		vivos += 1
		var node: Node3D = b.node
		var alvo_xz := Vector3(player.position.x, 0, player.position.z)
		var dist := node.position.distance_to(alvo_xz)
		if dist > 0.6:
			node.look_at(alvo_xz, Vector3.UP)
		var d := (alvo_xz - node.position)
		d.y = 0
		d = d.normalized() if d.length() > 0.01 else Vector3.FORWARD
		# Modos de verdade diferentes: mata-mata orbita a ~12m atirando; defesa
		# avanca ate 6.5m e aperta a cada onda; treino fica parado de alvo.
		# Visao: LOS + distancia; audicao: tiro recente alerta e atrai p/ a posicao.
		var ve_jogador := false
		if dist < 52.0:
			var qv := PhysicsRayQueryParameters3D.create(node.position + Vector3(0,1.5,0), player.position + Vector3(0,1.2,0))
			var hv := get_world_3d().direct_space_state.intersect_ray(qv)
			ve_jogador = not hv or hv.collider == player
		if ve_jogador:
			b.alerta = 4.0
		elif tempo - ultimo_tiro_t < 3.0 and node.position.distance_to(ultimo_tiro_pos) < 34.0:
			b.alerta = max(b.alerta, 2.5)
		else:
			b.alerta = max(0.0, b.alerta - delta)
		var dir_mov := Vector3.ZERO
		var vel_mov := 0.0
		if fase == "aquecimento":
			_bot_clip(b, "parado")
			continue
		if modo == "mata":
			if dist > 16.0:
				dir_mov = d
				vel_mov = b.vel
			elif dist > 7.0:
				b.strafe_t -= delta
				if b.strafe_t <= 0.0:
					b.strafe_t = rng.randf_range(1.4, 2.8)
					b.strafe_dir = -b.strafe_dir
				var tang: Vector3 = Vector3(-d.z, 0, d.x) * float(b.strafe_dir)
				dir_mov = (tang + d * clamp((dist - 12.0) * 0.12, -0.6, 0.6)).normalized()
				vel_mov = b.vel * 0.62
			else:
				dir_mov = -d
				vel_mov = b.vel * 0.7
		elif modo == "defesa" and dist > 6.5:
			dir_mov = d
			vel_mov = b.vel
		if vel_mov > 0.0:
			# Separacao: bots nao empilham no mesmo ponto.
			for outro in bots:
				if outro == b or outro.morto > 0:
					continue
				var sep: Vector3 = node.position - outro.node.position
				sep.y = 0
				if sep.length() > 0.01 and sep.length() < 2.3:
					dir_mov += sep.normalized() * 1.15
			dir_mov = dir_mov.normalized()
			# Desvio: testa leque de direcoes e usa a primeira livre (antes girava
			# 1.1 rad fixo e atravessava o conteiner de lado).
			var escolhida := Vector3.ZERO
			for giro in [0.0, 0.65, -0.65, 1.25, -1.25]:
				var cand := dir_mov.rotated(Vector3.UP, giro)
				var q := PhysicsRayQueryParameters3D.create(node.position + Vector3(0, 1, 0), node.position + Vector3(0, 1, 0) + cand * 1.9)
				if not get_world_3d().direct_space_state.intersect_ray(q):
					escolhida = cand
					break
			if escolhida != Vector3.ZERO:
				node.position += escolhida * vel_mov * delta
				node.position.x = clamp(node.position.x, -52, 52)
				node.position.z = clamp(node.position.z, -52, 52)
				node.position.y = 0
			var passo := sin(tempo * 8.5 + b.fase)
			b.corpo.position.y = abs(passo) * 0.02
			b.corpo.rotation = Vector3(0.10, PI, passo * 0.045)
			b.arma.position = Vector3(0.10, 1.32 + passo * 0.02, -0.32)
			_bot_clip(b, "correr")
		else:
			b.corpo.position.y = 0
			b.corpo.rotation = Vector3(0, PI, 0)
			b.arma.position = Vector3(0.10, 1.34, -0.42)
			_bot_clip(b, "parado" if modo == "treino" else "apontar")
		if b.flinch > 0:
			b.flinch -= delta
			b.corpo.rotation.x -= b.flinch * 0.55
			b.corpo.position.z = b.flinch * 0.25
		else:
			b.corpo.position.z = 0
		if b.tiro_anim > 0:
			b.tiro_anim -= delta
			b.arma.position.z = -0.34 + b.tiro_anim * 0.35
			b.arma.rotation_degrees.x = -b.tiro_anim * 28.0
		elif b.arma.rotation_degrees.x != 0.0:
			b.arma.rotation_degrees.x = 0.0
		if b.vida < 48.0 and modo == "mata" and ve_jogador:
			# Cobertura: recua p/ tras do conteiner mais proximo.
			var melhor_c := Vector3.ZERO
			var melhor_d := 999.0
			for r in obstaculos:
				var c := Vector3(r.position.x + r.size.x/2.0, 0, r.position.y + r.size.y/2.0)
				var dd := node.position.distance_to(c)
				if dd < melhor_d:
					melhor_d = dd; melhor_c = c
			if melhor_c != Vector3.ZERO:
				var atras: Vector3 = melhor_c + (melhor_c - alvo_xz).normalized() * 3.2
				atras.y = 0
				if node.position.distance_to(atras) > 0.8:
					node.position += (atras - node.position).normalized() * b.vel * 1.05 * delta
					node.position.y = 0
					_bot_clip(b, "correr")
		if modo != "treino" and fase == "combate":
			b.granada_cd -= delta
			if b.papel == "suporte" and b.alerta > 0 and dist > 10.0 and dist < 34.0 and b.granada_cd <= 0:
				b.granada_cd = rng.randf_range(9.0, 14.0)
				var eh_flash: bool = rng.randf() < 0.5
				var gnode2 := MeshInstance3D.new()
				var gsm2 := SphereMesh.new()
				gsm2.radius = 0.09; gsm2.height = 0.18
				gsm2.material = _mat(Color(0.85,0.85,0.9) if eh_flash else Color(0.2,0.32,0.2), 0.5, 0.3)
				gnode2.mesh = gsm2
				gnode2.position = node.position + Vector3(0, 1.7, 0)
				add_child(gnode2)
				var voo: float = clamp(dist / 16.0, 0.8, 1.6)
				granadas.append({"node":gnode2, "vel":(alvo_xz - node.position) / voo + Vector3.UP * (4.5 + dist * 0.12), "t":voo + 0.25, "do_jogador":false, "flash":eh_flash})
				killfeed.push_front(str(b.nome) + (" jogou FLASH!" if eh_flash else " jogou granada!"))
			b.cd -= delta
			if b.cd <= 0 and dist < 55 and (ve_jogador or b.alerta > 0):
				if b.rajada > 0:
					b.rajada -= 1
					b.cd = rng.randf_range(0.15, 0.24)
				else:
					b.rajada = rng.randi_range(2, 4)
					b.cd = rng.randf_range(1.05, 1.9) * (0.9 if modo == "defesa" and onda >= 4 else 1.0)
				b.tiro_anim = 0.22
				var origem: Vector3 = node.position + Vector3(0, 1.4, 0)
				var destino := player.position + Vector3(rng.randf_range(-0.7, 0.7), rng.randf_range(0.2, 1.2), rng.randf_range(-0.7, 0.7))
				var q := PhysicsRayQueryParameters3D.create(origem, destino)
				var hit := get_world_3d().direct_space_state.intersect_ray(q)
				# Tracer para na parede (antes atravessava o conteiner ate o jogador).
				var fim_tiro: Vector3 = hit.position if hit and hit.collider != player else destino
				_tracer(origem, fim_tiro, Color(1, 0.35, 0.25))
				_sfx("bot_tiro", clamp(14.0 / max(player.position.distance_to(b.node.position), 4.0), 0.08, 0.55))
				if not hit or hit.collider == player:
					var chance := clamp(1.05 - dist / 65.0, 0.22, 0.8)
					if modo == "defesa":
						chance = min(chance + 0.04 * float(onda - 1), 0.85)
					if rng.randf() < chance:
						var dano := rng.randf_range(5, 11)
						if modo == "defesa":
							dano += float(onda - 1) * 1.5
						vida -= dano
						dano_flash = 0.35
						_sfx("dano", 0.65)
						if vida <= 0:
							mortes += 1
							stats.mortes += 1
							if modo == "defesa":
								_fim(false)
							else:
								vida = 100
								player.position = Vector3(rng.randf_range(-20, 20), 1.6, 42)
								player.velocity = Vector3.ZERO
								pitch = 0
								pitch_alvo = 0
								msg = "Voce caiu! Renascendo..."
								msg_t = 2.0
	for b in remover:
		b.node.queue_free()
		bots.erase(b)
	if modo == "defesa" and vivos == 0 and estado == "partida":
		onda += 1
		if onda > 5:
			_fim(true)
		else:
			msg = "ONDA " + str(onda) + "!"
			msg_t = 2.5
			vida = min(100, vida + 35)
			reservas[0] += 64
			if arma_idx == 0:
				reserva += 64
			for i in 3 + onda: _spawn_bot()

func _atualizar_painel(s: Vector2, safe: Rect2) -> void:
	var aberto: bool = estado == "painel"
	painel_rect.visible = aberto
	avatar_rect.visible = aberto
	if not aberto:
		_set_text(lbl_painel, "")
		_set_text(lbl_painel_corpo, "")
		return
	var pw: float = min(1500.0, safe.size.x - 160.0)
	var ph: float = min(760.0, safe.size.y - 120.0)
	var px: float = s.x/2 - pw/2
	var py: float = s.y/2 - ph/2
	painel_rect.position = Vector2(px, py)
	painel_rect.size = Vector2(pw, ph)
	avatar_rect.position = Vector2(px + 36, py + 130)
	avatar_rect.size = Vector2(pw/2 - 110, ph - 280)
	var missoes := ["5 headshots", "vencer 1 mata-mata", "sobreviver 3 ondas", "12 alvos no treino"]
	var missao: String = missoes[Time.get_date_dict_from_system().day % 4]
	if painel_tipo == "perfil":
		_set_text(lbl_painel, "PERFIL")
		var kd: float = float(stats.abates) / max(float(stats.mortes), 1.0)
		var barra := ""
		for i in 10: barra += "█" if i < int(_xp_pct() * 10.0) else "░"
		var hist := "\n".join(historico) if historico.size() > 0 else "Nenhuma partida ainda. Joga a primeira!"
		_set_text(lbl_painel_corpo, "junior9yz   Nv. " + str(_nivel()) + "\nXP " + barra + "\n● " + str(recompensa_total) + " moedas    ◆ " + str(int(recompensa_total / 50)) + " gemas\n\nPartidas " + str(stats.partidas) + "   Vitorias " + str(stats.vitorias) + "\nAbates " + str(stats.abates) + "   Mortes " + str(stats.mortes) + "   K/D " + str(snapped(kd, 0.01)) + "\nMelhor modo: " + melhor_modo + "\nArma equipada: " + WEAPONS[arma_idx].nome + "   Skin: " + ["Padrao","Bronze","Neon","Ouro"][skin_idx] + "\nMissao do dia: " + missao + "\n\nHistorico recente:\n" + hist)
	elif painel_tipo == "armas":
		_set_text(lbl_painel, "ARMAS")
		var linhas := ""
		for i in WEAPONS.size():
			var w = WEAPONS[i]
			linhas += w.nome + "  dano " + str(w.dano) + "  pente " + str(w.pente) + "\n\n"
		_set_text(lbl_painel_corpo, linhas)
	elif painel_tipo == "config":
		_set_text(lbl_painel, "CONFIGURACOES")
		_set_text(lbl_painel_corpo, "Toque p/ alternar.\n\nGraficos: sombras + resolucao.\nSensibilidade fina em passos.\nSom, cor da mira e tamanho\ndos botoes do HUD.\n\nVibracao sempre desligada.")
	else:
		_set_text(lbl_painel, "SKINS")
		_set_text(lbl_painel_corpo, "Skins desbloqueaveis jogando,\nsem paywall.\n\nMoedas: " + str(recompensa_total) + "\n\n\n\n\n\n\n\n\n")
	lbl_painel.position = Vector2(px + 44, py + 28)
	lbl_painel_corpo.position = Vector2(px + pw/2 - 20, py + 132)
	lbl_painel_corpo.size = Vector2(pw/2 - 40, ph - 260)

func _atualizar_ui() -> void:
	var s := _vp()
	var safe := _safe()
	scope_rect.visible = estado == "partida" and ads and arma_idx == 1
	var alfa_dano := 0.0
	if estado == "partida":
		alfa_dano = clamp(dano_flash * 1.3, 0.0, 0.45)
		if vida < 30.0 and vida > 0.0:
			alfa_dano = max(alfa_dano, 0.14 + 0.07 * sin(tempo * 6.0))
	dano_rect.color = Color(0.85, 0.08, 0.05, alfa_dano)
	joy_base.visible = estado == "partida"
	joy_knob.visible = joy_base.visible
	if joy_base.visible:
		var centro_joy := joy_centro if joy_ativo else Vector2(safe.position.x + 270, safe.end.y - 270)
		joy_base.position = centro_joy - Vector2(85, 85)
		joy_knob.position = centro_joy + joy_vec * 85.0 - Vector2(40, 40)
	if estado == "editor":
		minimapa.visible = false
		for dot in minimapa_dots: dot.visible = false
		for zona in minimapa_zonas: zona.visible = false
		barra_vida.visible = false
		barra_vida_bg.visible = false
		painel_rect.visible = false
		avatar_rect.visible = false
		_set_text(lbl_painel, "")
		_set_text(lbl_painel_corpo, "")
		_set_text(lbl_moedas, "")
		_set_text(lbl_feed, "")
		_set_text(lbl_mapa, "")
		_set_text(lbl_chat, "")
		_set_text(lbl_titulo, "EDITOR DE HUD")
		lbl_titulo.position = Vector2(s.x / 2 - 300, safe.position.y + 150)
		_set_text(lbl_info, "Arraste os botoes para onde quiser e toque SALVAR")
		lbl_info.position = Vector2(s.x / 2 - 430, safe.position.y + 240)
		_set_text(lbl_hud, "")
		_set_text(lbl_mira, "")
	elif estado == "lobby" or estado == "painel":
		_set_text(lbl_feed, "")
		_set_text(lbl_mapa, "")
		minimapa.visible = false
		for dot in minimapa_dots: dot.visible = false
		for zona in minimapa_zonas: zona.visible = false
		barra_vida.visible = false
		barra_vida_bg.visible = false
		_set_text(lbl_chat, "Chat  •  junior9yz: bora mata-mata?" if estado == "lobby" else "")
		lbl_chat.position = Vector2(safe.position.x + 36, safe.end.y - 196)
		_set_text(lbl_moedas, "● " + str(recompensa_total) + " moedas    ◆ " + str(int(recompensa_total / 50)) + " gemas" if estado == "lobby" else "")
		lbl_moedas.position = Vector2(safe.end.x - 700, safe.position.y + 28)
		lbl_moedas.size = Vector2(660, 50)
		lbl_moedas.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
		_set_text(lbl_titulo, "NEXUS STRIKE" if estado == "lobby" else "")
		lbl_titulo.add_theme_font_size_override("font_size", 54)
		lbl_titulo.position = Vector2(safe.position.x + 36, safe.position.y + 30)
		lbl_titulo.size = Vector2(700, 80)
		var missoes := ["Missao do dia: 5 headshots", "Missao do dia: vencer 1 mata-mata", "Missao do dia: sobreviver 3 ondas", "Missao do dia: 12 alvos no treino"]
		var eventos := ["Evento: Noite Neon no Patio Zero", "Evento: Cacada de Headshots", "Evento: Defesa em Dobro", "Evento: Treino Premiado"]
		_set_text(lbl_info, ("Mapa: Patio Zero  •  " + missoes[Time.get_date_dict_from_system().day % 4]) if estado == "lobby" else "")
		lbl_info.position = Vector2(safe.position.x + 36, safe.position.y + 216)
		_set_text(lbl_hud, "")
		_set_text(lbl_mira, "")
		_atualizar_painel(s, safe)
	elif estado == "partida" or estado == "pausa":
		_set_text(lbl_chat, "")
		_set_text(lbl_moedas, "")
		_set_text(lbl_titulo, "PAUSADO" if estado == "pausa" else "")
		lbl_titulo.position = Vector2(s.x / 2 - 230, s.y / 2 - 230)
		_set_text(lbl_info, "")
		var objetivo := ""
		if modo == "mata":
			objetivo = "  ROUND " + str(round_atual) + "/3  ABATES " + str(pontos) + "/4  VENCIDOS " + str(rounds_vencidos)
		elif modo == "treino":
			objetivo = "  ALVOS " + str(pontos) + "/12"
		elif modo == "defesa":
			objetivo = "  ONDA " + str(onda) + "/5  ABATES " + str(pontos)
		var relogio := "%d:%02d" % [int(tempo) / 60, int(tempo) % 60]
		var aviso_mun := ""
		if WEAPONS[arma_idx].pente > 0 and recarregando <= 0.0:
			if municao == 0 and reserva == 0: aviso_mun = "  SEM MUNICAO"
			elif municao <= int(WEAPONS[arma_idx].pente * 0.25): aviso_mun = "  POUCA MUNICAO!"
		_set_text(lbl_hud, "♥ " + str(int(max(vida, 0))) + objetivo + "   " + relogio)
		lbl_hud.position = Vector2(s.x / 2 - 520, safe.position.y + 30)
		lbl_hud.size = Vector2(1040, 60)
		lbl_hud.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		_set_text(lbl_info, WEAPONS[arma_idx].nome + "  " + str(municao) + "/" + str(reserva) + ("  RECARREGANDO" if recarregando > 0 else aviso_mun))
		lbl_info.position = Vector2(safe.end.x - 760, safe.position.y + 158)
		lbl_info.size = Vector2(720, 54)
		lbl_info.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
		_set_text(lbl_feed, "\n".join(killfeed))
		lbl_feed.position = Vector2(safe.end.x - 520, safe.position.y + 222)
		lbl_feed.size = Vector2(480, 140)
		lbl_feed.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
		_set_text(lbl_mapa, "")
		# Minimapa grafico: jogador verde, bots vermelhos, barris laranja.
		var mm_tam := 238.0
		var mm_pos := Vector2(safe.position.x + 28, safe.position.y + 316)
		minimapa.visible = estado == "partida"
		minimapa.position = mm_pos
		minimapa.size = Vector2(mm_tam, mm_tam)
		var zonas_mm := [[Rect2(-16, -55, 32, 16), Color(0.35,0.5,0.75,0.5)], [Rect2(30, -25, 16, 14), Color(0.85,0.6,0.25,0.45)], [Rect2(-47, -30, 18, 48), Color(0.6,0.45,0.35,0.4)], [Rect2(-10, 12, 20, 12), Color(0.9,0.9,0.9,0.28)], [Rect2(-55, -55, 110, 110), Color(0,0,0,0)]]
		for zi in minimapa_zonas.size():
			var zr: Rect2 = zonas_mm[zi][0]
			minimapa_zonas[zi].visible = estado == "partida"
			minimapa_zonas[zi].color = zonas_mm[zi][1]
			minimapa_zonas[zi].position = mm_pos + Vector2((zr.position.x + 55.0) / 110.0, (zr.position.y + 55.0) / 110.0) * mm_tam
			minimapa_zonas[zi].size = zr.size / 110.0 * mm_tam
		var di := 0
		var pontos_mm: Array = [[player.position, Color(0.3,1,0.45), 14.0]]
		for b in bots:
			if b.morto <= 0: pontos_mm.append([b.node.position, Color(1,0.25,0.2), 11.0])
		for bar in barris:
			if bar.vivo: pontos_mm.append([bar.pos, Color(1,0.6,0.15), 8.0])
		for dot in minimapa_dots:
			if di < pontos_mm.size() and estado == "partida":
				var pp: Vector3 = pontos_mm[di][0]
				var dtam: float = pontos_mm[di][2]
				dot.visible = true
				dot.color = pontos_mm[di][1]
				dot.size = Vector2(dtam, dtam)
				dot.position = mm_pos + Vector2(clamp((pp.x + 55.0) / 110.0, 0.02, 0.98), clamp((pp.z + 55.0) / 110.0, 0.02, 0.98)) * mm_tam - Vector2(dtam, dtam) / 2.0
			else:
				dot.visible = false
			di += 1
		barra_vida_bg.visible = estado == "partida"
		barra_vida.visible = estado == "partida"
		barra_vida_bg.position = Vector2(safe.position.x + 36, safe.position.y + 262)
		barra_vida_bg.size = Vector2(360, 22)
		barra_vida.position = barra_vida_bg.position + Vector2(2, 2)
		barra_vida.size = Vector2(356.0 * clamp(vida, 0.0, 100.0) / 100.0, 18)
		barra_vida.color = Color(0.25,0.9,0.4,0.95) if vida >= 30.0 else Color(0.95,0.25,0.15,0.95)
		if estado == "pausa":
			_set_text(lbl_hud, "")
			_set_text(lbl_info, "PLACAR  Abates " + str(pontos) + "  Mortes " + str(mortes) + "  Vida " + str(int(max(vida,0))) + "  Recompensa total " + str(recompensa_total))
			lbl_info.position = Vector2(s.x / 2 - 520, s.y / 2 - 150)
			lbl_info.size = Vector2(1040, 60)
			lbl_info.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		var mira := ""
		if estado == "partida":
			mira = "✕" if hitmark > 0 or hitmark_abate > 0 or dano_flash > 0 else ("⊕" if scope_rect.visible else "+")
		_set_text(lbl_mira, mira)
		var mira_cor := "hit" if hitmark > 0 or hitmark_abate > 0 else ("dano" if dano_flash > 0 else "normal")
		if mira_cor != _mira_estado:
			_mira_estado = mira_cor
			lbl_mira.add_theme_color_override("font_color", Color(1, 0.3, 0.2) if mira_cor == "hit" else (Color(1, 0.15, 0.1) if mira_cor == "dano" else [Color(0.4,1,0.6), Color(1,0.55,0.15), Color(0.4,0.8,1), Color.WHITE][mira_cor_idx]))
		var mira_tam := 38 if ads else (58 if vel_suave.length() > 0.65 else 46)
		if hitmark_abate > 0: mira_tam = 62
		if lbl_mira.get_theme_font_size("font_size") != mira_tam:
			lbl_mira.add_theme_font_size_override("font_size", mira_tam)
		lbl_mira.position = Vector2(s.x / 2 - 30, s.y / 2 - 34)
		lbl_mira.size = Vector2(60, 60)
	else:
		minimapa.visible = false
		for dot in minimapa_dots: dot.visible = false
		for zona in minimapa_zonas: zona.visible = false
		barra_vida.visible = false
		barra_vida_bg.visible = false
		painel_rect.visible = false
		avatar_rect.visible = false
		_set_text(lbl_painel, "")
		_set_text(lbl_painel_corpo, "")
		_set_text(lbl_moedas, "")
		_set_text(lbl_chat, "")
		_set_text(lbl_titulo, "FIM DE JOGO")
		lbl_titulo.position = Vector2(s.x / 2 - 280, s.y / 2 - 220)
		_set_text(lbl_info, "")
		_set_text(lbl_hud, "")
		_set_text(lbl_mira, "")
	_set_text(lbl_msg, msg if msg_t > 0 else "")
	lbl_msg.position = Vector2(s.x / 2 - 500, safe.position.y + 120)
	lbl_msg.size = Vector2(1000, 70)
	lbl_msg.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
