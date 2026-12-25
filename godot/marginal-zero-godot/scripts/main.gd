extends Node3D
## Marginal Zero - Godot. Cidade original inspirada em Los Angeles:
## centro, palmeiras, orla/pier, colinas, drift, corrida e HUD touch. Sem paywall.

const CarPhysicsScript := preload("res://scripts/car_physics_controller.gd")
const CarTuningScript := preload("res://scripts/car_tuning_garage.gd")
const StreetCameraScript := preload("res://scripts/street_camera_rig.gd")
const CarAudioVfxScript := preload("res://scripts/car_audio_vfx.gd")
const StreetWorldScript := preload("res://scripts/street_world_systems.gd")
const MobileHudScript := preload("res://scripts/mobile_racing_hud.gd")
const StreetLifeScript := preload("res://scripts/street_life_systems.gd")

var car: CarPhysicsController
var visual_root: Node3D
var headlights: Array = []
var tuning: CarTuningGarage
var audio_vfx: CarAudioVfx
var world_systems: StreetWorldSystems
var hud: MobileRacingHud
var life: StreetLifeSystems
var sun_light: DirectionalLight3D
var world_environment_res: Environment
var sky_material_res: ProceduralSkyMaterial
var walker: Node3D
var walk_heading := 0.0
var owned_cars: Array = ["kaze"]
var selected_car := "kaze"
var chunks: Array = []
var always_chunk: Node3D
var marking_transforms_white: Array[Transform3D] = []
var marking_transforms_yellow: Array[Transform3D] = []
var hud_traffic_positions: Array = []
var hud_update_timer := 0.0
var collision_cooldown := 0.0
var manual_gearbox := false
var garage_sliders := {}
var refreshing_sliders := false
var camera: StreetCameraRig
var person_anchor: Node3D
var wheel_spinners: Array = []
var front_pivots: Array = []
var buildings: Array = []
var traffic: Array = []
var pedestrians: Array = []
var opponents: Array = []
var neon_mats: Array = []
var underglow: OmniLight3D
var tail_mats: Array = []
var prop_colliders: Array = [] ## [pos, size] de props/trees/containers
var breakable_poles: Array = [] ## postes que caem ao bater forte
var parked_cars: Array = []
var interact_zones: Array = []
var interact_button: Button
var current_context: Dictionary = {}
var radio_player: AudioStreamPlayer
var radio_station := 0
var outfit_index := 0
var damage_smoke: GPUParticles3D
var dent_mesh: MeshInstance3D
var ped_cooldown := 0.0
const GAME_NAME := "Marginal Zero: Noite Sem Lei"

var state := "lobby"
var velocity := Vector3.ZERO
var heading := 0.0
var cam_heading := 0.0
var steer_current := 0.0
var gas_value := 0.0
var brake_value := 0.0
var nitro := 100.0
var credits := 128450
var xp := 0
var level := 27
var engine_level := 0
var tire_level := 0
var nitro_level := 0
var paint_index := 0
var character_index := 0
var race_mode := false
var race_position := 1
var map_ui: Control
var race_time := 0.0
var checkpoint_index := 0
var drift_score := 0.0
var drift_combo := 1.0
var drift_grace := 0.0
var objective_done := 0
var elapsed := 0.0
var near_miss_cooldown := 0.0

var touch := {"gas": false, "brake": false, "left": false, "right": false, "drift": false, "nitro": false}
var lobby_ui: Control
var garage_ui: Control
var person_ui: Control
var pause_ui: Control
var pre_pause_state := "drive"
var pause_velocity := Vector3.ZERO
var meet_cooldown := 0.0
var car_addon_nodes: Array = [] ## placa/neon/farois do Kaze (somem em outro modelo)
var walker_player: AnimationPlayer
var last_objective_text := ""
var last_interact_text := ""
var profile_label: Label
var objective_label: Label
var popup_label: Label
var garage_label: Label
var checkpoint_node: Node3D
var beep_player: AudioStreamPlayer
var mat_cache := {}
var facade_mats: Array = []
var facade_mats_mid: Array = []
var facade_mats_tall: Array = []
var asphalt_mat: StandardMaterial3D
var asphalt_mat_v: StandardMaterial3D
var asphalt_mat_h: StandardMaterial3D
var sidewalk_mat: StandardMaterial3D
var sidewalk_ground_mat: StandardMaterial3D
var curb_mat: StandardMaterial3D
var facade_pbr_mat: StandardMaterial3D

const CITY_LIMIT := 128.0
const CHECKPOINTS := [Vector3(72, 0, -72), Vector3(72, 0, 72), Vector3(-72, 0, 72), Vector3(-72, 0, -72), Vector3(0, 0, -96)]
const PEOPLE := [
	"res://assets/pessoa-rally_driver_man_01.glb",
	"res://assets/pessoa-rally_driver_woman_01.glb",
	"res://assets/pessoa-crowd_mechanic_man_navy_overalls.glb",
	"res://assets/pessoa-crowd_spectator_woman_pink_tshirt.glb",
	"res://assets/pessoa-crowd_spectator_man_red_shirt_cap.glb",
]
const CAR_CATALOG := [
	{"id": "kaze", "name": "Kaze Coupe 34", "price": 0, "path": "res://assets/kaze-coupe-34.glb", "scale": 2.3, "y": 0.76},
	{"id": "hatch", "name": "Hatch Sports MZ", "price": 38000, "path": "res://assets/kenney/car-kit/hatchback-sports.glb", "scale": 1.55, "y": -0.1},
	{"id": "sedan", "name": "Sedan Sports MZ", "price": 45000, "path": "res://assets/kenney/car-kit/sedan-sports.glb", "scale": 1.55, "y": -0.1},
	{"id": "suv", "name": "SUV Luxo MZ", "price": 72000, "path": "res://assets/kenney/car-kit/suv-luxury.glb", "scale": 1.55, "y": -0.1},
	{"id": "taxi", "name": "Taxi Marginal", "price": 25000, "path": "res://assets/kenney/car-kit/taxi.glb", "scale": 1.55, "y": -0.1},
]
const PAINTS := [Color(0.1, 0.85, 1), Color(1, 0.2, 0.75), Color(1, 0.55, 0.1), Color(0.45, 1, 0.35), Color(0.65, 0.35, 1)]

func _ready() -> void:
	_load_save()
	_setup_input_actions()
	_make_materials()
	_build_environment()
	_build_chunks()
	_build_city()
	_build_marking_multimeshes()
	_build_car()
	_build_people()
	_build_systems()
	_build_traffic()
	_build_showcase_cars()
	_build_parked_cars()
	_build_interiors_and_zones()
	# Colisores por ultimo: loja, carros estacionados/vitrine e props
	# registrados depois da cidade tambem precisam entrar no corpo estatico.
	_build_static_colliders()
	_build_checkpoint()
	_build_audio()
	_build_damage_visual()
	_build_ui()
	_finish_systems_setup()
	_set_state("lobby")
	_popup(GAME_NAME.to_upper())

func _setup_input_actions() -> void:
	# Ações nomeadas para teclado/controle; touch entra pelos sinais do HUD.
	var actions := {
		"mz_gas": [KEY_W, KEY_UP], "mz_brake": [KEY_S, KEY_DOWN],
		"mz_left": [KEY_A, KEY_LEFT], "mz_right": [KEY_D, KEY_RIGHT],
		"mz_handbrake": [KEY_SPACE], "mz_nitro": [KEY_SHIFT],
		"mz_shift_up": [KEY_E], "mz_shift_down": [KEY_Q],
		"mz_camera": [KEY_C], "mz_light": [KEY_L], "mz_gearbox": [KEY_G],
		"mz_interact": [KEY_F], "mz_radio": [KEY_R],
	}
	for action in actions:
		if not InputMap.has_action(action):
			InputMap.add_action(action)
		for key in actions[action]:
			var event := InputEventKey.new()
			event.physical_keycode = key
			InputMap.action_add_event(action, event)

func _process(delta: float) -> void:
	elapsed += delta
	_update_people(delta)
	_update_breakable_poles(delta)
	_update_context(delta)
	_update_damage_visual(delta)
	if life != null:
		life.update_life(delta, state == "drive")
		if state == "garage" or state == "person":
			life.update_garage_walk(person_anchor, delta)
		if objective_label != null:
			var objective_now := life.objective_text()
			if objective_now != last_objective_text:
				last_objective_text = objective_now
				objective_label.text = objective_now
	meet_cooldown = maxf(0.0, meet_cooldown - delta)
	if world_systems != null:
		world_systems.update_systems(delta)
	if state == "drive":
		_update_drive(delta)
	elif state == "walk":
		_update_walk(delta)
	else:
		_update_showcase_camera(delta)
	if popup_label != null and popup_label.modulate.a > 0.0:
		popup_label.modulate.a = maxf(0.0, popup_label.modulate.a - delta * 0.45)

# ------------------------------------------------------------------ gameplay
func _update_drive(delta: float) -> void:
	# Entrada unificada: TouchScreenButton do HUD + teclado + controle.
	# Convenção da física: steer -1 esquerda, +1 direita.
	var steer_target := 0.0
	if touch.left or Input.is_action_pressed("mz_left"):
		steer_target -= 1.0
	if touch.right or Input.is_action_pressed("mz_right"):
		steer_target += 1.0
	steer_target += Input.get_joy_axis(0, JOY_AXIS_LEFT_X)
	steer_target = clampf(steer_target, -1.0, 1.0)
	var gas_target := 1.0 if (touch.gas or Input.is_action_pressed("mz_gas")) else 0.0
	var brake_target := 1.0 if (touch.brake or Input.is_action_pressed("mz_brake")) else 0.0
	gas_target = maxf(gas_target, Input.get_joy_axis(0, JOY_AXIS_TRIGGER_RIGHT))
	brake_target = maxf(brake_target, Input.get_joy_axis(0, JOY_AXIS_TRIGGER_LEFT))
	var handbrake: bool = touch.drift or Input.is_action_pressed("mz_handbrake") or Input.is_joy_button_pressed(0, JOY_BUTTON_B)
	var boosting: bool = touch.nitro or Input.is_action_pressed("mz_nitro") or Input.is_joy_button_pressed(0, JOY_BUTTON_A)
	if Input.is_action_just_pressed("mz_shift_up") or Input.is_joy_button_pressed(0, JOY_BUTTON_RIGHT_SHOULDER):
		car.shift_up()
	if Input.is_action_just_pressed("mz_shift_down"):
		car.shift_down()
	if Input.is_action_just_pressed("mz_camera"):
		_popup("CAMERA: " + camera.cycle_view())
	if Input.is_action_just_pressed("mz_light"):
		_popup("FAROL LIGADO" if tuning.toggle_headlights() else "FAROL DESLIGADO")
	if Input.is_action_just_pressed("mz_radio"):
		_cycle_radio()
	if Input.is_action_just_pressed("mz_gearbox"):
		manual_gearbox = not manual_gearbox
		car.set_manual_gearbox(manual_gearbox)
		_popup("CAMBIO MANUAL (Q/E)" if manual_gearbox else "CAMBIO AUTOMATICO")
	car.set_inputs(gas_target, brake_target, steer_target, handbrake, boosting)

	# Telemetria real da física RayCast alimenta HUD, drift e recompensas.
	velocity = car.linear_velocity
	heading = car.global_rotation.y
	cam_heading = heading
	steer_current = car.steer_value
	gas_value = car.throttle_value
	brake_value = car.brake_value
	nitro = car.nitro_amount * 100.0
	for m in tail_mats:
		m.emission_energy_multiplier = 5.2 if brake_value > 0.08 else 2.4
	if audio_vfx != null:
		audio_vfx.set_brake_light_value(brake_value)
	_update_traffic_collision(delta)
	collision_cooldown = maxf(0.0, collision_cooldown - delta)
	near_miss_cooldown = maxf(0.0, near_miss_cooldown - delta)

	var drift_angle := absf(car.slip_angle_deg)
	if car.is_drifting and drift_angle > 13.0:
		drift_grace = 2.2
		drift_combo = minf(5.0, drift_combo + delta * 0.35)
		drift_score += drift_angle * absf(car.forward_speed) * 0.11 * drift_combo * delta
		hud.set_drift_text("DRIFT %d
x%.1f MULTIPLICADOR" % [int(drift_score), drift_combo])
	else:
		drift_grace -= delta
		if drift_grace <= 0.0:
			if drift_score > 50.0:
				var reward := int(drift_score)
				credits += reward
				objective_done = mini(3, objective_done + 1)
				_popup("DRIFT +$%d" % reward)
				_refresh_profile()
			# Zera sempre: placar pequeno nao fica guardado p/ somar depois
			# nem o multiplicador fica alto sem estar driftando.
			drift_score = 0.0
			drift_combo = 1.0
			hud.set_drift_text("")

	hud_update_timer -= delta
	if hud_update_timer <= 0.0:
		hud_update_timer = 0.05
		hud.update_telemetry(car.speed_kmh, car.rpm, car.gear, car.boost_pressure, nitro)
		hud_traffic_positions.clear()
		for t in traffic:
			hud_traffic_positions.append(Vector2(t.node.global_position.x, t.node.global_position.z))
		for o in opponents:
			hud_traffic_positions.append(Vector2(o.node.global_position.x, o.node.global_position.z))
		var cp: Vector3 = CHECKPOINTS[clampi(checkpoint_index, 0, CHECKPOINTS.size() - 1)]
		hud.update_minimap(Vector2(car.global_position.x, car.global_position.z), heading, Vector2(cp.x, cp.z), hud_traffic_positions)
	_update_checkpoint(delta)

func _update_traffic_collision(_delta: float) -> void:
	# Tráfego é visual/PathFollow; a resposta ao jogador é impulso suave e
	# dano, sem teletransportar o RigidBody nem travar o carro.
	for t in traffic:
		var other: Node3D = t.node
		var diff := car.global_position - other.global_position
		diff.y = 0.0
		var dist := diff.length()
		if dist < 3.3 and dist > 0.01 and collision_cooldown <= 0.0:
			collision_cooldown = 0.8
			car.apply_central_impulse(diff.normalized() * car.mass * 2.2)
			car.linear_velocity *= 0.72
			world_systems.add_damage(4.0)
			audio_vfx.notify_impact(0.55)
			camera.add_shake(0.45)
			_popup("BATIDA!")
			if car.speed_kmh > 42.0 and life != null:
				life.add_wanted(1, "BATIDA")
		elif dist < 5.4 and car.speed_kmh > 58.0 and near_miss_cooldown <= 0.0:
			near_miss_cooldown = 2.5
			credits += 150
			drift_combo = minf(5.0, drift_combo + 0.5)
			_popup("QUASE! +$150")
			_refresh_profile()

func _update_checkpoint(delta: float) -> void:
	if race_mode:
		race_time += delta
		var cp_alvo: Vector3 = CHECKPOINTS[checkpoint_index]
		var minha_dist := car.global_position.distance_to(cp_alvo)
		race_position = 1
		for o in opponents:
			if o.node.global_position.distance_to(cp_alvo) < minha_dist:
				race_position += 1
		hud.set_race_text("CORRIDA  POS %d/%d  CP %d/5  %.1fs" % [race_position, opponents.size() + 1, checkpoint_index + 1, race_time])
	else:
		hud.set_race_text("")

func _on_checkpoint_reached(index: int) -> void:
	credits += 800
	xp += 40
	if xp >= 500:
		xp -= 500
		level += 1
		credits += 2500
		_popup("NIVEL %d  +$2500" % level)
	else:
		_popup("CHECKPOINT +$800")
	_beep()
	checkpoint_index = world_systems.active_checkpoint
	if index == CHECKPOINTS.size() - 1:
		if race_mode:
			var premio := maxi(2000, 9000 - race_position * 1200)
			credits += premio
			xp += 120
			_popup("CHEGOU EM %d  %.1fs  +$%d" % [race_position, race_time, premio])
			race_time = 0.0
			race_mode = false
		# Circuito recomeca no checkpoint 1 (mundo aberto segue pontuando).
		checkpoint_index = 0
		world_systems.set_active_checkpoint(0)
	_refresh_profile()
	_save()

func _on_drift_zone_points(points: float) -> void:
	drift_score += points * drift_combo
	drift_grace = maxf(drift_grace, 1.2)

func _on_radar_triggered(kmh: float, reward: int) -> void:
	credits += reward
	_popup("RADAR %d km/h  +$%d" % [int(kmh), reward])
	_refresh_profile()

func _on_service_station_used() -> void:
	_popup("POSTO ZERO: PARE E USE O BOTAO DE ACAO P/ REPARAR")
	_beep()

func _on_car_impact(strength: float) -> void:
	if state != "drive":
		return
	world_systems.add_damage(strength * 9.0)
	audio_vfx.notify_impact(strength)
	camera.add_shake(strength)

func _update_showcase_camera(delta: float) -> void:
	if state == "garage" or state == "person":
		tuning.set_garage_camera_active(true)
		tuning.update_garage_camera(delta, car.global_position)
		return
	tuning.set_garage_camera_active(false)
	var center := car.global_position + Vector3(1.2, 0.9, 0)
	var angle := elapsed * 0.22 + 2.55
	var desired := center + Vector3(sin(angle) * 8.8, 2.7, cos(angle) * 8.8)
	camera.global_position = camera.global_position.lerp(desired, clampf(delta * 3.0, 0.0, 1.0))
	camera.look_at(center, Vector3.UP)
	camera.fov = lerpf(camera.fov, 58.0, delta * 3.0)

# ------------------------------------------------------------------ materiais
func _mat(color: Color, roughness := 0.8, emission := 0.0, metallic := 0.0) -> StandardMaterial3D:
	var key := "%s|%.2f|%.2f|%.2f" % [color.to_html(), roughness, emission, metallic]
	if mat_cache.has(key):
		return mat_cache[key]
	var m := StandardMaterial3D.new()
	m.albedo_color = color
	m.roughness = roughness
	m.metallic = metallic
	if emission > 0.0:
		m.emission_enabled = true
		m.emission = color
		m.emission_energy_multiplier = emission
	mat_cache[key] = m
	return m

func _facade_texture(base: Color, seed_value: int) -> ImageTexture:
	var rng := RandomNumberGenerator.new()
	rng.seed = seed_value
	var img := Image.create(1024, 1024, false, Image.FORMAT_RGBA8)
	img.fill(base)
	for y in range(0, 1024, 4):
		var shade := 0.92 + 0.08 * sin(float(y) * 0.05)
		img.fill_rect(Rect2i(0, y, 1024, 2), Color(base.r * shade, base.g * shade, base.b * shade))
	for row in range(14):
		for col in range(12):
			var x := 34 + col * 82
			var y := 34 + row * 70
			img.fill_rect(Rect2i(x - 4, y - 4, 58, 52), Color(0.05, 0.06, 0.09))
			var lit := rng.randf()
			var wc := Color(0.08, 0.13, 0.2)
			if lit > 0.42:
				wc = Color(1.0, rng.randf_range(0.62, 0.86), 0.34) if rng.randf() > 0.25 else Color(0.55, 0.82, 1.0)
			img.fill_rect(Rect2i(x, y, 50, 44), wc)
			img.fill_rect(Rect2i(x + 23, y, 3, 44), Color(0.04, 0.05, 0.08))
	return ImageTexture.create_from_image(img)

func _make_materials() -> void:
	var bases := [Color(0.46, 0.48, 0.55), Color(0.6, 0.5, 0.44), Color(0.37, 0.46, 0.59), Color(0.64, 0.59, 0.52), Color(0.42, 0.42, 0.47)]
	for i in bases.size():
		var m := StandardMaterial3D.new()
		m.albedo_texture = _facade_texture(bases[i], 1000 + i * 77)
		m.roughness = 0.72
		m.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
		facade_mats.append(m)
	# Repeticao ~1 textura a cada 8 m em cada eixo: rua vertical/horizontal
	# tem material proprio, senao o asfalto estica 20x num sentido so.
	asphalt_mat = _pbr_material("asphalt", Color(0.36, 0.39, 0.46), 0.38, 0.12, Vector3(2.4, 2.4, 1))
	asphalt_mat_v = _pbr_material("asphalt", Color(0.36, 0.39, 0.46), 0.38, 0.12, Vector3(1.4, 32, 1))
	asphalt_mat_h = _pbr_material("asphalt", Color(0.36, 0.39, 0.46), 0.38, 0.12, Vector3(32, 1.4, 1))
	sidewalk_mat = _pbr_material("sidewalk", Color(0.58, 0.59, 0.62), 0.72, 0.04, Vector3(2, 2, 1))
	sidewalk_ground_mat = _pbr_material("sidewalk", Color(0.5, 0.51, 0.55), 0.78, 0.03, Vector3(34, 34, 1))
	curb_mat = _mat(Color(0.52, 0.54, 0.58), 0.8)
	facade_pbr_mat = _pbr_material("facade", Color(0.55, 0.55, 0.57), 0.68, 0.05, Vector3(3, 3, 1))
	# Fachadas geradas mantêm janelas acesas; roughness/normal 4K entram por cima.
	# Tres alturas de repeticao: predio alto nao estica a janela p/ 5 m.
	var facade_rough := _load_texture_4k("facade", "roughness")
	var facade_normal := _load_texture_4k("facade", "normal_gl")
	for m in facade_mats:
		m.roughness = 0.62
		m.emission_enabled = true
		m.emission = Color(1, 0.85, 0.6)
		m.emission_texture = m.albedo_texture
		m.emission_energy_multiplier = 0.3
		if facade_rough != null:
			m.roughness_texture = facade_rough
		if facade_normal != null:
			m.normal_enabled = true
			m.normal_texture = facade_normal
			m.normal_scale = 0.35
		var mid: StandardMaterial3D = m.duplicate()
		mid.uv1_scale = Vector3(1, 2.2, 1)
		facade_mats_mid.append(mid)
		var tall: StandardMaterial3D = m.duplicate()
		tall.uv1_scale = Vector3(1, 4.0, 1)
		facade_mats_tall.append(tall)

func _load_texture_4k(kind: String, map_name: String) -> Texture2D:
	var base := "res://assets/textures_4k/%s_4k_%s" % [kind, map_name]
	for ext in [".jpg", ".png", ".webp"]:
		if ResourceLoader.exists(base + ext):
			return load(base + ext) as Texture2D
	if kind == "asphalt":
		var legacy := {"color": "res://assets/asfalto-Color.jpg", "normal_gl": "res://assets/asfalto-NormalGL.jpg", "roughness": "res://assets/asfalto-Roughness.jpg"}
		if legacy.has(map_name) and ResourceLoader.exists(legacy[map_name]):
			return load(legacy[map_name]) as Texture2D
	return null

func _pbr_material(kind: String, tint: Color, roughness: float, metallic: float, uv_scale: Vector3) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	var color_tex := _load_texture_4k(kind, "color")
	var normal_tex := _load_texture_4k(kind, "normal_gl")
	var rough_tex := _load_texture_4k(kind, "roughness")
	m.albedo_color = tint
	if color_tex != null:
		m.albedo_texture = color_tex
	if normal_tex != null:
		m.normal_enabled = true
		m.normal_texture = normal_tex
		m.normal_scale = 0.75
	if rough_tex != null:
		m.roughness_texture = rough_tex
	m.roughness = roughness
	m.metallic = metallic
	m.metallic_specular = 0.85 if kind == "asphalt" else 0.55
	m.uv1_scale = uv_scale
	m.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	return m

func _build_chunks() -> void:
	always_chunk = Node3D.new()
	always_chunk.name = "Chunk_Sempre"
	add_child(always_chunk)
	for gx in range(-3, 3):
		for gz in range(-3, 3):
			var chunk := Node3D.new()
			var center := Vector3(float(gx) * 48.0 + 24.0, 0, float(gz) * 48.0 + 24.0)
			chunk.name = "Chunk_%d_%d" % [gx + 3, gz + 3]
			add_child(chunk)
			chunks.append({"node": chunk, "center": center, "radius": 42.0})

func _chunk_for(pos: Vector3, size: Vector3) -> Node3D:
	if always_chunk == null or maxf(size.x, size.z) > 58.0:
		return always_chunk if always_chunk != null else self
	var best: Node3D = always_chunk
	var best_dist := INF
	for entry in chunks:
		var d := Vector2(pos.x - entry.center.x, pos.z - entry.center.z).length_squared()
		if d < best_dist:
			best_dist = d
			best = entry.node
	return best

func _static_parent(parent: Node, pos: Vector3, size: Vector3) -> Node:
	return _chunk_for(pos, size) if parent == self else parent

func _build_marking_multimeshes() -> void:
	# Faixas viárias em 2 draw calls (branco/amarelo), não centenas de MeshInstance.
	_make_box_multimesh(marking_transforms_white, _mat(Color(0.9, 0.94, 1), 0.35, 0.25), "FaixasBrancas")
	_make_box_multimesh(marking_transforms_yellow, _mat(Color(1, 0.72, 0.12), 0.35, 0.35), "FaixasAmarelas")
	marking_transforms_white.clear()
	marking_transforms_yellow.clear()

func _make_box_multimesh(transforms: Array[Transform3D], mat: Material, node_name: String) -> void:
	if transforms.is_empty():
		return
	var mesh := BoxMesh.new()
	mesh.size = Vector3.ONE
	mesh.material = mat
	var mm := MultiMesh.new()
	mm.transform_format = MultiMesh.TRANSFORM_3D
	mm.mesh = mesh
	mm.instance_count = transforms.size()
	for i in transforms.size():
		mm.set_instance_transform(i, transforms[i])
	var inst := MultiMeshInstance3D.new()
	inst.name = node_name
	inst.multimesh = mm
	inst.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	inst.visibility_range_end = 240.0
	always_chunk.add_child(inst)

func _queue_marking(pos: Vector3, size: Vector3, yellow: bool) -> void:
	var basis := Basis.from_scale(size)
	var xf := Transform3D(basis, pos)
	if yellow:
		marking_transforms_yellow.append(xf)
	else:
		marking_transforms_white.append(xf)

func _build_static_colliders() -> void:
	var body := StaticBody3D.new()
	body.name = "ColisoresCidade"
	body.collision_layer = 1
	body.collision_mask = 0
	add_child(body)
	_add_static_box(body, Vector3(0, -0.06, 0), Vector3(272, 0.12, 272))
	_add_static_box(body, Vector3(-CITY_LIMIT - 1.0, 3, 0), Vector3(2, 6, 272))
	_add_static_box(body, Vector3(CITY_LIMIT + 1.0, 3, 0), Vector3(2, 6, 272))
	_add_static_box(body, Vector3(0, 3, -CITY_LIMIT - 1.0), Vector3(272, 6, 2))
	_add_static_box(body, Vector3(0, 3, CITY_LIMIT + 1.0), Vector3(272, 6, 2))
	for rect in buildings:
		var r: Rect2 = rect
		_add_static_box(body, Vector3(r.get_center().x, 7.0, r.get_center().y), Vector3(r.size.x, 14.0, r.size.y))
	for entry in prop_colliders:
		var shape := CollisionShape3D.new()
		var box := BoxShape3D.new()
		box.size = entry[1]
		shape.shape = box
		shape.position = entry[0]
		body.add_child(shape)
		if entry.size() < 3:
			entry.append(shape)
		else:
			entry[2] = shape
	for pole in breakable_poles:
		var shape := CollisionShape3D.new()
		var cyl := CylinderShape3D.new()
		cyl.radius = float(pole["radius"])
		cyl.height = float(pole["height"])
		shape.shape = cyl
		shape.position = Vector3(pole["pos"].x, float(pole["height"]) * 0.5, pole["pos"].z)
		body.add_child(shape)
		pole["shape"] = shape

func _add_prop_collider(pos: Vector3, size: Vector3) -> int:
	prop_colliders.append([pos, size])
	return prop_colliders.size() - 1

func _inside_building(x: float, z: float, margin := 0.8) -> bool:
	# True se o ponto cai dentro de algum predio (props nao nascem la dentro).
	for rect in buildings:
		var r: Rect2 = rect
		if r.grow(margin).has_point(Vector2(x, z)):
			return true
	# Loja 24h entra em buildings depois dos props; confere na mao.
	if Rect2(-23, -14, 11, 12).grow(margin).has_point(Vector2(x, z)):
		return true
	return false

func _model_aabb(node: Node3D) -> AABB:
	# AABB local medido do modelo (transforms acumulados na mao, sem
	# depender de estar na arvore): base p/ colisor justo e farol alinhado.
	var min_point := Vector3.INF
	var max_point := -Vector3.INF
	var stack: Array = [[node, Transform3D.IDENTITY]]
	while not stack.is_empty():
		var item: Array = stack.pop_back()
		var current: Node = item[0]
		var xf: Transform3D = item[1]
		if current is Node3D and current != node:
			xf = xf * (current as Node3D).transform
		if current is MeshInstance3D:
			var aabb := xf * (current as MeshInstance3D).get_aabb()
			min_point = min_point.min(aabb.position)
			max_point = max_point.max(aabb.position + aabb.size)
		for child in current.get_children():
			stack.append([child, xf])
	if min_point.x == INF:
		return AABB(Vector3(-1, 0, -2), Vector3(2, 1.5, 4))
	return AABB(min_point, max_point - min_point)

func _register_breakable(root_node: Node3D, pos: Vector3, radius := 0.32, height := 6.0) -> void:
	breakable_poles.append({"root": root_node, "pos": pos, "radius": radius,
		"height": height, "fallen": false, "fall_t": 0.0, "axis": Vector3.RIGHT, "shape": null})

func _road_clear(x: float, z: float, margin := 6.9) -> bool:
	# True se o ponto esta fora de todas as pistas (grade + anelar).
	for i in range(-4, 5):
		var o := float(i) * 24.0
		if absf(x - o) < margin or absf(z - o) < margin:
			return false
	if absf(x - 120.0) < 7.4 or absf(z - 120.0) < 7.4 or absf(z + 120.0) < 7.4:
		return false
	return true

func _update_breakable_poles(delta: float) -> void:
	for pole in breakable_poles:
		var root_node: Node3D = pole["root"]
		if root_node == null or not is_instance_valid(root_node):
			continue
		if pole["fallen"]:
			if float(pole["fall_t"]) < 1.0:
				pole["fall_t"] = minf(1.0, float(pole["fall_t"]) + delta * 0.85)
				var t: float = pole["fall_t"]
				var ang := (t * t) * 1.48 # acelera e deita no chao
				if t > 0.92:
					ang -= sin((t - 0.92) * 40.0) * 0.02 # quique final
				root_node.transform.basis = Basis(pole["axis"], ang)
			continue
		if state != "drive" or car == null:
			continue
		var diff := car.global_position - Vector3(pole["pos"].x, car.global_position.y, pole["pos"].z)
		if diff.length() < 1.75 and car.speed_kmh > 26.0:
			pole["fallen"] = true
			pole["fall_t"] = 0.0
			var away := car.linear_velocity
			away.y = 0.0
			if away.length() < 0.5:
				away = -diff
			away = away.normalized()
			pole["axis"] = Vector3.UP.cross(away).normalized()
			if pole["shape"] != null:
				(pole["shape"] as CollisionShape3D).set_deferred("disabled", true)
			car.linear_velocity *= 0.82
			world_systems.add_damage(3.5)
			audio_vfx.notify_impact(0.7)
			camera.add_shake(0.55)
			_popup("POSTE DERRUBADO!")
			if life != null:
				life.add_wanted(1, "DANO A PATRIMONIO")

func _add_static_box(body: StaticBody3D, pos: Vector3, size: Vector3) -> void:
	var shape := CollisionShape3D.new()
	var box := BoxShape3D.new()
	box.size = size
	shape.shape = box
	shape.position = pos
	body.add_child(shape)

func _box(parent: Node, pos: Vector3, size: Vector3, mat: Material) -> MeshInstance3D:
	var mesh := BoxMesh.new()
	mesh.size = size
	var inst := MeshInstance3D.new()
	inst.mesh = mesh
	inst.position = pos
	inst.material_override = mat
	var maior := maxf(size.x, maxf(size.y, size.z))
	inst.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if maior > 4.0 else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	inst.visibility_range_end = 320.0 if maior > 12.0 else (210.0 if maior > 3.0 else 150.0)
	_static_parent(parent, pos, size).add_child(inst)
	return inst

func _cyl(parent: Node, pos: Vector3, radius: float, height: float, mat: Material, top_radius := -1.0) -> MeshInstance3D:
	var mesh := CylinderMesh.new()
	mesh.top_radius = radius if top_radius < 0.0 else top_radius
	mesh.bottom_radius = radius
	mesh.height = height
	mesh.radial_segments = 14
	var inst := MeshInstance3D.new()
	inst.mesh = mesh
	inst.position = pos
	inst.material_override = mat
	inst.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if height > 2.4 else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	inst.visibility_range_end = 220.0
	_static_parent(parent, pos, Vector3(radius * 2.0, height, radius * 2.0)).add_child(inst)
	return inst

func _sphere(parent: Node, pos: Vector3, radius: float, mat: Material) -> MeshInstance3D:
	var mesh := SphereMesh.new()
	mesh.radius = radius
	mesh.height = radius * 2.0
	mesh.radial_segments = 18
	mesh.rings = 12
	var inst := MeshInstance3D.new()
	inst.mesh = mesh
	inst.position = pos
	inst.material_override = mat
	_static_parent(parent, pos, Vector3.ONE * radius * 2.0).add_child(inst)
	return inst

func _sign(parent: Node, text: String, pos: Vector3, color: Color, size := 96, rot_y := 0.0) -> Label3D:
	var label := Label3D.new()
	label.text = text
	label.font_size = size
	label.modulate = color
	label.outline_size = 12
	label.outline_modulate = Color(0.01, 0.01, 0.04, 0.95)
	label.position = pos
	label.rotation.y = rot_y
	label.pixel_size = 0.012
	label.no_depth_test = false
	_static_parent(parent, pos, Vector3.ONE).add_child(label)
	return label

func _build_environment() -> void:
	var world_env := WorldEnvironment.new()
	var env := Environment.new()
	var sky := Sky.new()
	var sky_mat := ProceduralSkyMaterial.new()
	sky_mat.sky_top_color = Color(0.05, 0.1, 0.3)
	sky_mat.sky_horizon_color = Color(0.85, 0.38, 0.24)
	sky_mat.ground_bottom_color = Color(0.05, 0.04, 0.08)
	sky_mat.ground_horizon_color = Color(0.3, 0.16, 0.18)
	sky.sky_material = sky_mat
	sky_material_res = sky_mat
	world_environment_res = env
	env.background_mode = Environment.BG_SKY
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.55, 0.62, 0.85)
	env.ambient_light_energy = 0.95
	env.reflected_light_source = Environment.REFLECTION_SOURCE_SKY
	env.fog_enabled = true
	env.fog_light_color = Color(0.3, 0.24, 0.38)
	env.fog_density = 0.0022
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = 1.08
	env.glow_enabled = true
	env.glow_intensity = 0.65
	env.glow_strength = 1.05
	env.glow_bloom = 0.06
	env.adjustment_enabled = true
	env.adjustment_brightness = 1.05
	env.adjustment_contrast = 1.1
	env.adjustment_saturation = 1.18
	world_env.environment = env
	add_child(world_env)
	var moon := DirectionalLight3D.new()
	moon.rotation_degrees = Vector3(-24, -48, 0)
	moon.light_color = Color(1.0, 0.62, 0.36)
	moon.light_energy = 1.55
	moon.shadow_enabled = true
	sun_light = moon
	moon.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS
	moon.directional_shadow_max_distance = 190.0
	add_child(moon)
	camera = StreetCameraScript.new()
	camera.position = Vector3(-7, 3, 16)
	camera.fov = 62.0
	camera.far = 650.0
	add_child(camera)

func _build_city() -> void:
	_box(self, Vector3(0, -0.16, 0), Vector3(272, 0.3, 272), sidewalk_ground_mat)
	# Ruas molhadas em grade, calcadas elevadas e faixas.
	for i in range(-4, 5):
		var o := float(i) * 24.0
		_box(self, Vector3(o, 0.015, 0), Vector3(11, 0.05, 256), asphalt_mat_v)
		_box(self, Vector3(0, 0.02, o), Vector3(256, 0.05, 11), asphalt_mat_h)
		for s in [-5.85, 5.85]:
			_box(self, Vector3(o + s, 0.1, 0), Vector3(0.7, 0.2, 256), curb_mat)
			_box(self, Vector3(0, 0.1, o + s), Vector3(256, 0.2, 0.7), curb_mat)
		for d in range(-12, 13):
			if d % 2 == 0:
				continue
			var p := float(d) * 10.0
			_queue_marking(Vector3(o - 2.7, 0.055, p), Vector3(0.22, 0.02, 3.4), false)
			_queue_marking(Vector3(o + 2.7, 0.055, p), Vector3(0.22, 0.02, 3.4), false)
			_queue_marking(Vector3(p, 0.06, o - 2.7), Vector3(3.4, 0.02, 0.22), false)
			_queue_marking(Vector3(p, 0.06, o + 2.7), Vector3(3.4, 0.02, 0.22), false)
		_queue_marking(Vector3(o - 0.28, 0.065, 0), Vector3(0.18, 0.02, 256), true)
		_queue_marking(Vector3(o + 0.28, 0.065, 0), Vector3(0.18, 0.02, 256), true)
		_queue_marking(Vector3(0, 0.07, o - 0.28), Vector3(256, 0.02, 0.18), true)
		_queue_marking(Vector3(0, 0.07, o + 0.28), Vector3(256, 0.02, 0.18), true)
	# Faixas de pedestres nos cruzamentos centrais.
	for gx in range(-2, 3):
		for gz in range(-2, 3):
			for s in range(-2, 3):
				_queue_marking(Vector3(gx * 24.0 + s * 1.7, 0.075, gz * 24.0 - 6.8), Vector3(0.9, 0.02, 2.6), false)
				_queue_marking(Vector3(gx * 24.0 - 6.8, 0.075, gz * 24.0 + s * 1.7), Vector3(2.6, 0.02, 0.9), false)
	var rng := RandomNumberGenerator.new()
	rng.seed = 20261221
	var shop_names := ["NOITE PARTS", "ACAI 24H", "LAVAGEM 24H", "PNEUS MZ", "RAMEN ZERO", "TUNING", "CAFE TURBO", "OFICINA 24H"]
	var neon := [Color(1, 0.2, 0.75), Color(0.15, 0.85, 1), Color(1, 0.55, 0.1), Color(0.55, 0.35, 1), Color(0.3, 1, 0.55)]
	for gx in range(-4, 4):
		for gz in range(-4, 4):
			var cx := float(gx) * 24.0 + 12.0
			var cz := float(gz) * 24.0 + 12.0
			if absf(cx) < 15.0 and absf(cz) < 15.0:
				continue
			if cx < -66.0:
				continue # orla/praia a oeste, sem predio na areia
			if cx == 36.0 and cz == 36.0:
				continue # lote do posto
			# Teto 11,5: entre as bordas das ruas cabem 13 m; maior que
			# isso o predio invade a pista e engole poste/arvore da calcada.
			var w := rng.randf_range(9.5, 11.5)
			var d := rng.randf_range(9.5, 11.5)
			var h := rng.randf_range(9.0, 24.0) # bairros baixos
			if cz < -18.0 and absf(cx) < 55.0:
				h = rng.randf_range(34.0, 72.0) # centro alto ao norte
			elif absf(cx) < 40.0 and absf(cz) < 40.0:
				h = rng.randf_range(20.0, 44.0)
			_box(self, Vector3(cx, 0.12, cz), Vector3(16.5, 0.24, 16.5), sidewalk_mat)
			var facade_set: Array = facade_mats if h < 18.0 else (facade_mats_mid if h < 38.0 else facade_mats_tall)
			_box(self, Vector3(cx, h * 0.5 + 0.2, cz), Vector3(w, h, d), facade_set[rng.randi_range(0, facade_set.size() - 1)])
			_box(self, Vector3(cx, h + 0.45, cz), Vector3(w + 0.5, 0.5, d + 0.5), _mat(Color(0.08, 0.09, 0.12), 0.7))
			buildings.append(Rect2(cx - w * 0.5, cz - d * 0.5, w, d))
			# Loja no terreo: vitrine acesa, toldo e letreiro neon.
			if rng.randf() < 0.72:
				var nc: Color = neon[rng.randi_range(0, neon.size() - 1)]
				var front_z := cz - d * 0.5 - 0.12
				_box(self, Vector3(cx, 1.7, front_z), Vector3(w * 0.82, 3.0, 0.18), _mat(Color(0.55, 0.78, 0.95), 0.12, 0.85, 0.4))
				_box(self, Vector3(cx, 3.55, front_z - 0.55), Vector3(w * 0.88, 0.18, 1.3), _mat(nc.darkened(0.35), 0.5, 0.5))
				_sign(self, shop_names[rng.randi_range(0, shop_names.size() - 1)], Vector3(cx, 4.55, front_z - 0.25), nc, 92)
				# Reflexo neon no asfalto molhado.
				var pool := _box(self, Vector3(cx, 0.085, front_z - 3.2), Vector3(w * 0.75, 0.015, 5.5), _mat(Color(nc.r, nc.g, nc.b, 0.32), 0.1, 1.1, 0.5))
				pool.material_override.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	# Avenida anelar nova: leste industrial, sul residencial e norte do centro.
	_box(self, Vector3(120, 0.03, 0), Vector3(12, 0.05, 256), asphalt_mat_v)
	_box(self, Vector3(0, 0.03, 120), Vector3(256, 0.05, 12), asphalt_mat_h)
	_box(self, Vector3(24, 0.03, -120), Vector3(192, 0.05, 12), asphalt_mat_h)
	for d in range(-12, 13):
		if d % 2 == 0:
			continue
		var pp := float(d) * 10.0
		_queue_marking(Vector3(120, 0.08, pp), Vector3(0.24, 0.02, 3.6), true)
		_queue_marking(Vector3(pp, 0.08, 120), Vector3(3.6, 0.02, 0.24), true)
	_build_districts(rng)
	_build_la_landmarks(rng)
	_build_garage_store()
	_build_viaduct()
	_build_street_props(rng)
	_build_kenney_district(rng)


func _build_districts(rng: RandomNumberGenerator) -> void:
	# Distritos com identidade propria: marina/orla, industrial leste,
	# bairro sul e centro norte. Props fora das pistas, sem colisor-parede.
	_sign(self, "ORLA / MARINA", Vector3(-72, 7.5, -24), Color(0.35, 0.9, 1), 96, PI / 2.0)
	_sign(self, "DISTRITO INDUSTRIAL", Vector3(108, 8.5, -36), Color(1, 0.62, 0.2), 92, -PI / 2.0)
	_sign(self, "BAIRRO SUL", Vector3(0, 7.5, 108), Color(0.55, 1, 0.65), 96, PI)
	_sign(self, "CENTRO", Vector3(0, 10.5, -108), Color(0.85, 0.92, 1), 104)
	# Marina: barcos simples com mastro/vela e farol no pier.
	for i in range(6):
		var bz := -72.0 + float(i) * 24.0
		var hull := _box(self, Vector3(-112, 0.55, bz), Vector3(3.2, 1.0, 8.5), _mat(Color(0.9, 0.92, 0.95), 0.35, 0.15, 0.3))
		hull.rotation.y = rng.randf_range(-0.12, 0.12)
		_cyl(self, Vector3(-112, 4.2, bz), 0.09, 7.0, _mat(Color(0.75, 0.78, 0.82), 0.4, 0, 0.6))
		var sail := _box(self, Vector3(-111.4, 4.0, bz + 1.4), Vector3(0.06, 5.6, 2.8), _mat(Color(0.96, 0.95, 0.9), 0.8, 0.25))
		sail.rotation.x = 0.18
	_add_prop_collider(Vector3(-116, 5.5, 42), Vector3(3.0, 11.0, 3.0))
	_cyl(self, Vector3(-116, 5.5, 42), 1.5, 11.0, _mat(Color(0.92, 0.9, 0.86), 0.55, 0.2))
	_cyl(self, Vector3(-116, 8.2, 42), 1.58, 1.6, _mat(Color(0.85, 0.12, 0.14), 0.5, 0.5))
	_sphere(self, Vector3(-116, 11.4, 42), 0.85, _mat(Color(1, 0.9, 0.55), 0.25, 3.0))
	# Industrial: conteineres coloridos, postes de energia e barreiras Kenney.
	var cont := [Color(0.75, 0.25, 0.12), Color(0.1, 0.4, 0.75), Color(0.12, 0.6, 0.35), Color(0.9, 0.55, 0.1), Color(0.45, 0.3, 0.7)]
	for i in range(14):
		var cz := -84.0 + float(i) * 12.0
		_box(self, Vector3(108, 1.3, cz), Vector3(5.5, 2.6, 10.5), _mat(cont[i % cont.size()], 0.55, 0.08, 0.35))
		_add_prop_collider(Vector3(108, 1.3, cz), Vector3(5.5, 2.6, 10.5))
		if i % 3 == 0:
			# Segundo andar apoiado no de baixo (antes 2/3 flutuavam no ar).
			_box(self, Vector3(108, 3.9, cz), Vector3(5.5, 2.6, 10.5), _mat(cont[(i + 2) % cont.size()], 0.55, 0.08, 0.35))
		if i % 2 == 0:
			_place_kenney("res://assets/kenney/city-kit-roads/electricity-pole.glb", Vector3(102.6, 0, cz + 5.0), 9.0, PI / 2.0)
			_place_kenney("res://assets/kenney/city-kit-roads/construction-light.glb", Vector3(113.5, 0, cz - 4.0), 7.0)
	# Bairro sul: casas Kenney, arvores e placas de pare/aviso.
	for i in range(8):
		var hx := -84.0 + float(i) * 24.0
		_place_kenney("res://assets/kenney/city-kit-suburban/building-type-%s.glb" % ["a", "c", "h", "j", "m", "t", "a", "c"][i], Vector3(hx, 0, 108), 8.0, PI)
		_place_kenney("res://assets/kenney/city-kit-suburban/tree-small.glb", Vector3(hx + 8.0, 0, 104), 7.0)
		_place_kenney("res://assets/kenney/city-kit-roads/road-sign-stop.glb", Vector3(hx + 6.2, 0, 112.5), 7.0, PI)
	# Centro norte: torres extras e placas de aviso.
	for i in range(7):
		var tx := -72.0 + float(i) * 24.0
		_place_kenney("res://assets/kenney/city-kit-commercial/%s.glb" % ["building-c", "building-e", "low-detail-building-wide-a", "building-skyscraper-c", "building-a", "building-g", "low-detail-building-a"][i], Vector3(tx, 0, -108), 8.5)
		_place_kenney("res://assets/kenney/city-kit-roads/light-curved-double.glb", Vector3(tx + 6.3, 0, -113.5), 9.0)
	# Guard-rail da avenida costeira e cones da anelar.
	for z in range(-96, 97, 12):
		_box(self, Vector3(-78.2, 0.65, float(z)), Vector3(0.22, 0.55, 11.4), _mat(Color(0.62, 0.68, 0.76), 0.35, 0.2, 0.7))
		_box(self, Vector3(126.2, 0.65, float(z)), Vector3(0.22, 0.55, 11.4), _mat(Color(0.62, 0.68, 0.76), 0.35, 0.2, 0.7))
		_add_prop_collider(Vector3(-78.2, 0.65, float(z)), Vector3(0.35, 1.1, 11.4))
		_add_prop_collider(Vector3(126.2, 0.65, float(z)), Vector3(0.35, 1.1, 11.4))

func _place_kenney(path: String, pos: Vector3, scale_value: float, rot_y := 0.0) -> Node3D:
	if not ResourceLoader.exists(path):
		return null
	var scene := load(path) as PackedScene
	if scene == null:
		return null
	var node := scene.instantiate() as Node3D
	node.position = pos
	node.rotation.y = rot_y
	node.scale = Vector3.ONE * scale_value
	_chunk_for(pos, Vector3.ONE * scale_value).add_child(node)
	# Colisao justa medida do modelo real (escala+rotacao aplicadas):
	# predio/casa/dumpster/barreira caixa do tamanho visual, arvore tronco,
	# poste quebravel. Caixa fixa antiga deixava entrar 2-3 m na fachada.
	if path.contains("building") or path.contains("skyscraper") or path.contains("dumpster") or path.contains("barrier"):
		if absf(pos.x) < 128.0 and absf(pos.z) < 128.0:
			var local := _model_aabb(node)
			var corners: Array[Vector3] = []
			for cx in [local.position.x, local.position.x + local.size.x]:
				for cz in [local.position.z, local.position.z + local.size.z]:
					corners.append(Vector3(cx, 0, cz).rotated(Vector3.UP, rot_y) * scale_value)
			var min_x := INF
			var max_x := -INF
			var min_z := INF
			var max_z := -INF
			for c in corners:
				min_x = minf(min_x, c.x)
				max_x = maxf(max_x, c.x)
				min_z = minf(min_z, c.z)
				max_z = maxf(max_z, c.z)
			var height := clampf(local.size.y * scale_value, 0.5, 14.0)
			_add_prop_collider(
				Vector3(pos.x + (min_x + max_x) * 0.5, height * 0.5, pos.z + (min_z + max_z) * 0.5),
				Vector3(maxf(max_x - min_x, 0.4), height, maxf(max_z - min_z, 0.4)))
	elif path.contains("tree"):
		_add_prop_collider(Vector3(pos.x, 1.6, pos.z), Vector3(0.7, 3.2, 0.7))
	elif path.contains("pole") or path.contains("light-curved") or path.contains("traffic-light"):
		_register_breakable(node, pos, 0.34, 6.5)
	elif path.contains("sign") and not path.contains("sign-highway"):
		_register_breakable(node, pos, 0.3, 5.0)
	# sign-highway e portico sobre a rua: sem colisor invisivel no meio dela.
	return node

func _build_kenney_district(rng: RandomNumberGenerator) -> void:
	# Kenney CC0 em escala urbana: skyline comercial ao norte, casas ao sul/leste
	# e props de rua nos cruzamentos. Fica fora das pistas para não regredir o carro.
	var towers := ["building-skyscraper-a", "building-skyscraper-c", "building-skyscraper-e", "building-g", "building-a", "building-b"]
	for i in range(11):
		var x := -72.0 + float(i) * 15.0
		_place_kenney("res://assets/kenney/city-kit-commercial/%s.glb" % towers[i % towers.size()], Vector3(x, 0, -136), rng.randf_range(10.0, 12.0), rng.randf_range(-0.08, 0.08))
	var houses := ["building-type-a", "building-type-c", "building-type-h", "building-type-j", "building-type-m", "building-type-t"]
	for i in range(9):
		var x := -72.0 + float(i) * 18.0
		_place_kenney("res://assets/kenney/city-kit-suburban/%s.glb" % houses[i % houses.size()], Vector3(x, 0, 135), 8.0, PI)
		_place_kenney("res://assets/kenney/city-kit-suburban/tree-large.glb", Vector3(x + 7.5, 0, 112), 8.0)
	for i in range(7):
		var z := -72.0 + float(i) * 24.0
		_place_kenney("res://assets/kenney/city-kit-commercial/%s.glb" % towers[(i + 2) % towers.size()], Vector3(136, 0, z), 10.0, -PI / 2.0)
	# Props Roads nos cantos dos cruzamentos centrais (calcada, fora do predio).
	for gx in [-48.0, 0.0, 48.0]:
		for gz in [-48.0, 0.0, 48.0]:
			_place_kenney("res://assets/kenney/city-kit-roads/traffic-light.glb", Vector3(gx + 6.0, 0, gz - 6.0), 9.0, PI)
			_place_kenney("res://assets/kenney/city-kit-roads/light-curved.glb", Vector3(gx - 6.0, 0, gz + 6.0), 9.0, PI / 2.0)
			_place_kenney("res://assets/kenney/city-kit-roads/construction-cone.glb", Vector3(gx + 5.9, 0, gz + 5.9), 8.0)
	# Dumpsters no lote industrial, encostados no chao (antes flutuavam
	# 0,25 m e nasciam dentro do predio da esquina).
	for dz in [-60.0, -12.0, 36.0, 84.0]:
		_place_kenney("res://assets/kenney/city-kit-roads/dumpster.glb", Vector3(103.8, 0, dz), 6.0, 0.0)
	# Porticos sobre a rua principal, painel de frente p/ o transito.
	_place_kenney("res://assets/kenney/city-kit-roads/sign-highway.glb", Vector3(0, 0, -62), 10.0, PI / 2.0)
	_place_kenney("res://assets/kenney/city-kit-roads/sign-highway.glb", Vector3(0, 0, 62), 10.0, PI / 2.0)
	for i in range(8):
		_place_kenney("res://assets/kenney/city-kit-roads/construction-barrier.glb", Vector3(30.0 + float(i) * 1.8, 0, 41.6), 8.0, PI / 2.0)

func _palm(pos: Vector3, scale_value := 1.0, lean := 0.08) -> void:
	var root := Node3D.new()
	root.position = pos
	root.rotation.z = lean
	add_child(root)
	var trunk_mat := _mat(Color(0.32, 0.22, 0.14), 0.95)
	for i in range(5):
		var seg := _cyl(root, Vector3(float(i) * lean * 2.2, 1.0 + float(i) * 1.55, 0), 0.17 - float(i) * 0.018, 1.7, trunk_mat)
		seg.rotation.z = -lean * 1.6
	var top := Vector3(lean * 9.0, 8.7, 0)
	var leaf_mat := _mat(Color(0.04, 0.34, 0.13), 0.9)
	for i in range(9):
		var a := float(i) * TAU / 9.0
		var leaf := _box(root, top + Vector3(cos(a) * 1.65, 0.22 - absf(sin(a)) * 0.18, sin(a) * 1.65), Vector3(3.5, 0.07, 0.42), leaf_mat)
		leaf.rotation.y = -a
		leaf.rotation.z = -0.28
	_sphere(root, top + Vector3(0, -0.18, 0), 0.34, _mat(Color(0.2, 0.13, 0.07), 0.95))
	root.scale = Vector3.ONE * scale_value
	_add_prop_collider(Vector3(pos.x, 2.2, pos.z), Vector3(0.55, 4.4, 0.55))

func _build_la_landmarks(rng: RandomNumberGenerator) -> void:
	# Orla oeste: areia, mar, calcadao e pier proprio.
	_box(self, Vector3(-91, 0.08, 0), Vector3(34, 0.18, 228), _mat(Color(0.76, 0.62, 0.42), 0.95))
	var sea := _box(self, Vector3(-128, 0.12, 0), Vector3(42, 0.16, 240), _mat(Color(0.03, 0.34, 0.55), 0.08, 0.18, 0.65))
	sea.material_override.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	_box(self, Vector3(-75.5, 0.22, 0), Vector3(3.2, 0.28, 228), _mat(Color(0.58, 0.5, 0.44), 0.7))
	_box(self, Vector3(-98, 0.75, 24), Vector3(38, 0.55, 7), _mat(Color(0.42, 0.3, 0.2), 0.85))
	for x in range(-114, -79, 7):
		_cyl(self, Vector3(float(x), 0.25, 21.2), 0.28, 1.6, _mat(Color(0.25, 0.18, 0.12), 0.9))
		_cyl(self, Vector3(float(x), 0.25, 26.8), 0.28, 1.6, _mat(Color(0.25, 0.18, 0.12), 0.9))
	_sign(self, "PIER MARGINAL", Vector3(-91, 5.2, 24), Color(1, 0.62, 0.2), 104, PI / 2.0)
	# Colinas ao norte com letreiro proprio.
	for i in range(9):
		var hill := _sphere(self, Vector3(-120.0 + float(i) * 30.0, -7.0, -148.0 - float(i % 3) * 10.0), rng.randf_range(30.0, 44.0), _mat(Color(0.16, 0.24, 0.13), 1.0))
		hill.scale.y = 0.42
	_sign(self, "M A R G I N A L", Vector3(0, 18.5, -132), Color(0.96, 0.94, 0.88), 150)
	# Palmeiras nas avenidas e orla.
	for z in range(-96, 97, 16):
		_palm(Vector3(-79.6, 0.25, float(z)), rng.randf_range(0.9, 1.18), rng.randf_range(-0.05, 0.12))
		if _road_clear(7.4, float(z + 8)) and not _inside_building(7.4, float(z + 8), 1.0):
			_palm(Vector3(7.4, 0.2, float(z + 8)), rng.randf_range(0.82, 1.05), rng.randf_range(-0.08, 0.08))
		if _road_clear(-7.4, float(z)) and not _inside_building(-7.4, float(z), 1.0):
			_palm(Vector3(-7.4, 0.2, float(z)), rng.randf_range(0.82, 1.05), rng.randf_range(-0.08, 0.08))
	for x in range(-48, 97, 16):
		if _road_clear(float(x), 7.4) and not _inside_building(float(x), 7.4, 1.0):
			_palm(Vector3(float(x), 0.2, 7.4), rng.randf_range(0.8, 1.0), rng.randf_range(-0.07, 0.07))
	# Posto e estacionamento de bairro, nomes proprios.
	_box(self, Vector3(36, 0.14, 36), Vector3(19, 0.22, 19), asphalt_mat)
	_box(self, Vector3(36, 5.4, 36), Vector3(15, 0.45, 11), _mat(Color(0.92, 0.9, 0.86), 0.45, 0.25))
	_box(self, Vector3(36, 5.05, 30.35), Vector3(15.2, 0.5, 0.25), _mat(Color(1, 0.42, 0.08), 0.4, 1.4))
	_sign(self, "POSTO ZERO 24H", Vector3(36, 6.35, 30.1), Color(1, 0.55, 0.12), 92)
	for dx in [-4.5, 0.0, 4.5]:
		_box(self, Vector3(36 + dx, 0.95, 36), Vector3(0.9, 1.7, 0.65), _mat(Color(0.88, 0.9, 0.92), 0.35, 0.35, 0.35))
		_add_prop_collider(Vector3(36 + dx, 0.95, 36), Vector3(0.9, 1.9, 0.65))
		_box(self, Vector3(36 + dx, 1.25, 35.62), Vector3(0.62, 0.62, 0.08), _mat(Color(0.1, 0.55, 0.9), 0.25, 0.9))
	buildings.append(Rect2(29.5, 40.5, 13, 3))
	# Outdoor original e predio icone do centro.
	_cyl(self, Vector3(54, 5.0, -54), 0.28, 10.0, _mat(Color(0.18, 0.2, 0.24), 0.55, 0, 0.5))
	_box(self, Vector3(54, 11.2, -54), Vector3(13, 4.6, 0.35), _mat(Color(0.05, 0.22, 0.48), 0.35, 0.75))
	_sign(self, "MARGINAL ZERO\nDRIFT NA CIDADE", Vector3(54, 11.2, -53.72), Color(0.85, 0.96, 1), 82)
	_box(self, Vector3(12, 39, -60), Vector3(15, 78, 15), facade_mats_tall[2])
	_cyl(self, Vector3(12, 80.5, -60), 0.18, 5.0, _mat(Color(0.75, 0.8, 0.88), 0.35, 0.5, 0.7))
	buildings.append(Rect2(4.5, -67.5, 15, 15))

func _build_garage_store() -> void:
	# Garagem/lobby a direita da rua principal, como na imagem conceitual.
	var base := Vector3(17.5, 0, 8.0)
	_box(self, base + Vector3(0, 3.2, 0), Vector3(13, 6.4, 16), facade_pbr_mat)
	buildings.append(Rect2(base.x - 6.5, base.z - 8, 13, 16))
	_box(self, base + Vector3(-6.65, 2.0, 0), Vector3(0.25, 4.0, 13.5), _mat(Color(0.6, 0.84, 1), 0.08, 1.0, 0.5))
	for i in range(-2, 3):
		_box(self, base + Vector3(-6.85, 2.0, float(i) * 2.7), Vector3(0.12, 4.0, 0.18), _mat(Color(0.05, 0.08, 0.14), 0.4, 0.4))
	_box(self, base + Vector3(-6.8, 5.15, 0), Vector3(0.3, 1.25, 14.5), _mat(Color(0.03, 0.05, 0.1), 0.4, 0.35))
	_sign(self, "GARAGEM / LOBBY", base + Vector3(-7.05, 5.25, 0), Color(0.75, 0.94, 1), 104, -PI / 2.0)
	_sign(self, "NOITE\nSEM LEI", base + Vector3(-7.0, 8.6, -6.2), Color(0.9, 0.97, 1), 118, -PI / 2.0)
	_box(self, base + Vector3(-7.15, 7.0, -6.2), Vector3(0.18, 4.6, 0.18), _mat(Color(0.15, 0.8, 1), 0.3, 2.2))
	var light := OmniLight3D.new()
	light.position = base + Vector3(-8.5, 4.2, 0)
	light.light_color = Color(0.45, 0.78, 1)
	light.light_energy = 2.6
	light.omni_range = 24.0
	add_child(light)

func _build_viaduct() -> void:
	# Viaduto ao fundo com faixa azul, pilares e guard-rail.
	_box(self, Vector3(0, 9.0, -72), Vector3(190, 1.1, 13), _mat(Color(0.16, 0.18, 0.23), 0.55))
	_box(self, Vector3(0, 9.85, -65.8), Vector3(190, 0.55, 0.35), _mat(Color(0.35, 0.42, 0.52), 0.4, 0.25))
	_box(self, Vector3(0, 9.35, -65.55), Vector3(190, 0.16, 0.12), _mat(Color(0.15, 0.75, 1), 0.3, 2.0))
	for x in range(-84, 85, 24):
		_cyl(self, Vector3(float(x), 4.4, -72), 1.05, 8.8, _mat(Color(0.2, 0.22, 0.27), 0.65))
		buildings.append(Rect2(float(x) - 1.1, -73.1, 2.2, 2.2))

func _build_street_props(rng: RandomNumberGenerator) -> void:
	# Postes curvos simples com pocinha de luz, arvores, cones e lixeiras.
	for i in range(-4, 5):
		for j in range(-4, 5):
			if (i + j) % 2 != 0:
				continue
			var pos := Vector3(float(i) * 24.0 + 6.0, 0, float(j) * 24.0 + 6.0)
			# Poste com raiz propria na base: quebra e cai ao bater forte.
			var pole_root := Node3D.new()
			pole_root.position = pos
			add_child(pole_root)
			_cyl(pole_root, Vector3(0, 3.1, 0), 0.11, 6.2, _mat(Color(0.1, 0.11, 0.14), 0.5, 0, 0.5))
			_box(pole_root, Vector3(-0.75, 6.25, 0), Vector3(1.7, 0.14, 0.14), _mat(Color(0.1, 0.11, 0.14), 0.5))
			_box(pole_root, Vector3(-1.55, 6.15, 0), Vector3(0.72, 0.18, 0.34), _mat(Color(1, 0.84, 0.55), 0.3, 2.6))
			_register_breakable(pole_root, pos, 0.3, 6.2)
			var pool := _cyl(self, pos + Vector3(-1.55, 0.09, 0), 3.4, 0.02, _mat(Color(1, 0.78, 0.42, 0.2), 0.1, 0.9, 0.4))
			pool.material_override.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
			if (i * 3 + j) % 3 == 0:
				var light := OmniLight3D.new()
				light.position = Vector3(-1.55, 5.9, 0)
				light.light_color = Color(1, 0.8, 0.52)
				light.light_energy = 1.9
				light.omni_range = 23.0
				pole_root.add_child(light)
	for i in range(46):
		var side := 1.0 if i % 2 == 0 else -1.0
		var pos := Vector3(side * rng.randf_range(7.4, 8.2), 0, rng.randf_range(-96, 96))
		if i % 3 == 0:
			pos = Vector3(rng.randf_range(-96, 96), 0, side * rng.randf_range(7.4, 8.2))
		# Nunca no meio da via/cruzamento: empurra p/ o meio do quarteirao.
		var guard := 0
		while (not _road_clear(pos.x, pos.z) or _inside_building(pos.x, pos.z, 1.2)) and guard < 12:
			if i % 3 == 0:
				pos.x += 8.0
			else:
				pos.z += 8.0
			guard += 1
		if not _road_clear(pos.x, pos.z) or _inside_building(pos.x, pos.z, 1.2):
			continue
		_box(self, pos + Vector3(0, 0.32, 0), Vector3(1.5, 0.64, 1.5), _mat(Color(0.22, 0.23, 0.26), 0.6))
		_cyl(self, pos + Vector3(0, 1.65, 0), 0.14, 2.1, _mat(Color(0.16, 0.1, 0.06), 0.9))
		_sphere(self, pos + Vector3(0, 3.35, 0), rng.randf_range(1.15, 1.55), _mat(Color(0.035, 0.16, 0.07), 0.95))
		_sphere(self, pos + Vector3(0.55, 2.85, 0.3), 0.9, _mat(Color(0.05, 0.2, 0.09), 0.95))
		_add_prop_collider(Vector3(pos.x, 1.5, pos.z), Vector3(0.85, 3.0, 0.85))
	for i in range(18):
		# Cones no canto da calcada, nunca no meio da pista.
		var cx := float(rng.randi_range(-3, 3)) * 24.0 + (6.1 if i % 2 == 0 else -6.1)
		var cz := float(rng.randi_range(-3, 3)) * 24.0 + rng.randf_range(7.5, 10.5) * (1.0 if i % 3 else -1.0)
		var pos := Vector3(cx, 0, cz)
		_cyl(self, pos + Vector3(0, 0.42, 0), 0.3, 0.84, _mat(Color(1, 0.42, 0.08), 0.55, 0.25), 0.07)
		_cyl(self, pos + Vector3(0, 0.48, 0), 0.21, 0.16, _mat(Color(1, 1, 1), 0.4, 0.35), 0.16)
		_box(self, pos + Vector3(0, 0.03, 0), Vector3(0.62, 0.06, 0.62), _mat(Color(0.85, 0.35, 0.06), 0.6))
	# Semaforos no canto livre do cruzamento, verde aceso e os outros
	# apagados (antes os tres acesos ao mesmo tempo).
	for gx in [-48.0, 0.0, 48.0]:
		for gz in [-48.0, 0.0, 48.0]:
			var pos := Vector3(gx - 6.0, 0, gz - 6.0)
			var tl_root := Node3D.new()
			tl_root.position = pos
			add_child(tl_root)
			_cyl(tl_root, Vector3(0, 2.5, 0), 0.1, 5.0, _mat(Color(0.08, 0.09, 0.11), 0.5))
			_box(tl_root, Vector3(0, 5.15, 0), Vector3(0.42, 1.15, 0.42), _mat(Color(0.03, 0.04, 0.06), 0.5))
			_sphere(tl_root, Vector3(0, 5.5, -0.24), 0.13, _mat(Color(0.28, 0.04, 0.04), 0.35, 0.12))
			_sphere(tl_root, Vector3(0, 5.15, -0.24), 0.13, _mat(Color(0.3, 0.2, 0.04), 0.35, 0.12))
			_sphere(tl_root, Vector3(0, 4.8, -0.24), 0.13, _mat(Color(0.15, 1, 0.4), 0.3, 2.4))
			_register_breakable(tl_root, pos, 0.3, 5.4)

# ------------------------------------------------------------------ carro/pessoas
func _build_car() -> void:
	car = CarPhysicsScript.new()
	car.name = "KazeCoupe34"
	car.position = Vector3(0, 0.14, 10)
	car.collision_layer = 2
	car.collision_mask = 1
	add_child(car)
	visual_root = Node3D.new()
	visual_root.name = "Visual"
	car.add_child(visual_root)
	var scene := load("res://assets/kaze-coupe-34.glb") as PackedScene
	if scene != null:
		var model := scene.instantiate() as Node3D
		model.name = "CarModel"
		model.scale = Vector3.ONE * 2.3
		model.position = Vector3(0, 0.76, 0)
		model.rotation.y = PI
		visual_root.add_child(model)
	else:
		_box(visual_root, Vector3(0, 0.48, 0), Vector3(1.85, 0.52, 4.45), _mat(Color(0.05, 0.16, 0.85), 0.25, 0, 0.6))
		_box(visual_root, Vector3(0, 0.82, 0.2), Vector3(1.6, 0.48, 2.0), _mat(Color(0.04, 0.07, 0.13), 0.15, 0, 0.4))
	# Placa propria, neon lateral e underglow. Placa/neon/caixas de farol
	# sao dimensionados p/ o Kaze: ficam registrados e somem se o jogador
	# trocar p/ um modelo Kenney (senao flutuam fora da carroceria).
	car_addon_nodes.append(_box(visual_root, Vector3(0, 0.52, 2.31), Vector3(0.72, 0.24, 0.04), _mat(Color(0.92, 0.94, 0.96), 0.35, 0.35)))
	car_addon_nodes.append(_sign(visual_root, "MZ 0-199X", Vector3(0, 0.52, 2.35), Color(0.05, 0.08, 0.16), 42))
	for side in [-0.96, 0.96]:
		var strip_mat := _mat(PAINTS[paint_index], 0.3, 1.7)
		neon_mats.append(strip_mat)
		car_addon_nodes.append(_box(visual_root, Vector3(side, 0.34, 0), Vector3(0.045, 0.1, 3.65), strip_mat))
	underglow = OmniLight3D.new()
	underglow.position = Vector3(0, 0.28, 0)
	underglow.light_color = PAINTS[paint_index]
	underglow.light_energy = 1.8
	underglow.omni_range = 5.5
	visual_root.add_child(underglow)
	for side in [-0.62, 0.62]:
		car_addon_nodes.append(_box(visual_root, Vector3(side, 0.58, -2.29), Vector3(0.5, 0.19, 0.07), _mat(Color(1, 0.95, 0.8), 0.25, 2.0)))
		var tail := _mat(Color(1, 0.07, 0.12), 0.3, 2.2).duplicate() as StandardMaterial3D
		tail_mats.append(tail)
		car_addon_nodes.append(_box(visual_root, Vector3(side, 0.63, 2.29), Vector3(0.56, 0.2, 0.07), tail))
		var head := SpotLight3D.new()
		head.position = Vector3(side, 0.62, -2.24)
		head.rotation_degrees = Vector3(-5, 0, 0)
		head.light_color = Color(1, 0.93, 0.76)
		head.light_energy = 6.0
		head.spot_range = 58.0
		head.spot_angle = 31.0
		head.spot_attenuation = 0.85
		head.shadow_enabled = side < 0.0
		visual_root.add_child(head)
		headlights.append(head)
	var positions := [Vector3(-0.88, 0.34, -1.45), Vector3(0.88, 0.34, -1.45), Vector3(-0.88, 0.34, 1.45), Vector3(0.88, 0.34, 1.45)]
	for index in positions.size():
		var pivot := Node3D.new()
		pivot.position = positions[index]
		visual_root.add_child(pivot)
		var spinner := Node3D.new()
		pivot.add_child(spinner)
		var tire := _cyl(spinner, Vector3.ZERO, 0.34, 0.3, _mat(Color(0.015, 0.015, 0.02), 0.95))
		tire.rotation_degrees = Vector3(0, 0, 90)
		var hub := _cyl(spinner, Vector3.ZERO, 0.19, 0.32, _mat(Color(0.72, 0.76, 0.84), 0.28, 0, 0.8))
		hub.rotation_degrees = Vector3(0, 0, 90)
		for spoke in range(5):
			var bar := _box(spinner, Vector3.ZERO, Vector3(0.34, 0.055, 0.055), _mat(Color(0.55, 0.6, 0.7), 0.3, 0, 0.8))
			bar.rotation.x = float(spoke) * TAU / 5.0
		wheel_spinners.append(spinner)
		if index < 2:
			front_pivots.append(pivot)
	var pivots: Array = []
	for spinner in wheel_spinners:
		pivots.append(spinner.get_parent())
	car.setup_wheels(pivots, wheel_spinners)
	car.set_visual_body(visual_root)
	car.set_drive_enabled(false)
	car.freeze = true
	car.impact.connect(_on_car_impact)

func _build_systems() -> void:
	tuning = CarTuningScript.new()
	tuning.name = "CarTuningGarage"
	add_child(tuning)
	audio_vfx = CarAudioVfxScript.new()
	audio_vfx.name = "CarAudioVfx"
	car.add_child(audio_vfx)
	world_systems = StreetWorldScript.new()
	world_systems.name = "StreetWorldSystems"
	world_systems.view_distance = 135.0
	add_child(world_systems)
	audio_vfx.engine_volume_db = -13.0
	audio_vfx.tire_volume_db = -15.0
	audio_vfx.slip_threshold = 0.22
	audio_vfx.skid_pool_size = 384
	audio_vfx.skid_lifetime = 18.0
	audio_vfx.skid_width = 0.3
	hud = MobileHudScript.new()
	hud.minimap_world_radius = 155.0
	hud.name = "MobileRacingHud"
	add_child(hud)
	hud.touch_input.connect(_set_touch)
	hud.pause_requested.connect(func() -> void:
		if state == "drive" or state == "walk":
			pre_pause_state = state
			_set_state("pause"))
	hud.camera_requested.connect(func() -> void: _popup("CAMERA: " + camera.cycle_view()))
	hud.light_requested.connect(func() -> void: _popup("FAROL LIGADO" if tuning.toggle_headlights() else "FAROL DESLIGADO"))
	camera.setup(car)
	camera.set_active(false)

func _finish_systems_setup() -> void:
	var pivots: Array = []
	for spinner in wheel_spinners:
		pivots.append(spinner.get_parent())
	# Níveis antigos do save entram como ponto de partida do JSON novo.
	tuning.engine_level = maxi(tuning.engine_level, engine_level)
	tuning.tire_level = maxi(tuning.tire_level, tire_level)
	tuning.nitro_level = maxi(tuning.nitro_level, nitro_level)
	tuning.setup(car, car, visual_root, camera, underglow, headlights, tail_mats, neon_mats, pivots)
	_sync_levels_from_tuning()
	audio_vfx.setup(car)
	audio_vfx.set_wheel_pivots(pivots)
	audio_vfx.set_source_node(car)
	audio_vfx.set_active(false)
	world_systems.setup(car, car)
	for entry in chunks:
		world_systems.register_chunk(entry.node, entry.center, entry.radius)
	world_systems.create_event_areas(CHECKPOINTS, Vector3(0, 0, 0), Vector3(0, 0, -48), Vector3(36, 0, 36))
	world_systems.set_active_checkpoint(checkpoint_index)
	world_systems.checkpoint_reached.connect(_on_checkpoint_reached)
	world_systems.drift_zone_points.connect(_on_drift_zone_points)
	world_systems.radar_triggered.connect(_on_radar_triggered)
	world_systems.service_station_used.connect(_on_service_station_used)
	hud.set_drive_visible(false)
	life = StreetLifeScript.new()
	life.name = "StreetLifeSystems"
	add_child(life)
	life.setup(car, camera, sun_light, world_environment_res, sky_material_res)
	life.reward.connect(_on_life_reward)
	if FileAccess.file_exists("user://marginal-zero.json"):
		var sv: Variant = JSON.parse_string(FileAccess.get_file_as_string("user://marginal-zero.json"))
		if sv is Dictionary:
			life.missions_done = int(sv.get("missoes", 0))
			life.mission_index = life.missions_done
			life._refresh_marker()
	life.popup.connect(_popup)
	_build_walker()
	if selected_car != "kaze":
		_apply_car_model(selected_car)

func _sync_levels_from_tuning() -> void:
	engine_level = tuning.engine_level
	tire_level = tuning.tire_level
	nitro_level = tuning.nitro_level
	paint_index = tuning.paint_index

func _spawn_person(path: String, pos: Vector3, rot_y: float, anim: String) -> Node3D:
	var scene := load(path) as PackedScene
	var holder := Node3D.new()
	holder.position = pos
	holder.rotation.y = rot_y
	add_child(holder)
	if scene == null:
		_box(holder, Vector3(0, 0.9, 0), Vector3(0.48, 1.05, 0.3), _mat(Color(0.1, 0.25, 0.75), 0.8))
		_sphere(holder, Vector3(0, 1.68, 0), 0.21, _mat(Color(0.72, 0.5, 0.38), 0.8))
		return holder
	var model := scene.instantiate() as Node3D
	holder.add_child(model)
	var player := model.find_child("AnimationPlayer", true, false) as AnimationPlayer
	if player != null:
		var names := player.get_animation_list()
		var chosen := ""
		for n in names:
			if String(n).to_lower().contains(anim):
				chosen = String(n)
				break
		if chosen == "" and names.size() > 0:
			chosen = String(names[0])
		if chosen != "":
			player.get_animation(chosen).loop_mode = Animation.LOOP_LINEAR
			player.play(chosen)
	return holder

func _build_people() -> void:
	person_anchor = Node3D.new()
	add_child(person_anchor)
	_refresh_person()
	# Pedestres animados nas calcadas, nunca na rua.
	var rng := RandomNumberGenerator.new()
	rng.seed = 777
	for i in range(14):
		var vertical := i % 2 == 0
		var lane := float(rng.randi_range(-3, 3)) * 24.0 + (7.4 if i % 4 < 2 else -7.4)
		var start := rng.randf_range(-84, 84)
		var pos := Vector3(lane, 0.24, start) if vertical else Vector3(start, 0.24, lane)
		var node := _spawn_person(PEOPLE[i % PEOPLE.size()], pos, 0.0, "andar")
		pedestrians.append({"node": node, "vertical": vertical, "dir": 1.0 if i % 3 else -1.0, "speed": rng.randf_range(1.0, 1.55)})

func _refresh_person() -> void:
	for child in person_anchor.get_children():
		child.queue_free()
	var path: String = PEOPLE[character_index % PEOPLE.size()]
	var scene := load(path) as PackedScene
	if scene == null:
		return
	var model := scene.instantiate() as Node3D
	model.name = "PilotoModelo"
	model.scale = Vector3.ONE * 1.08
	model.position = Vector3(2.65, 0.14, 11.4)
	model.rotation.y = -0.65
	person_anchor.add_child(model)
	var palco := _cyl(person_anchor, Vector3(2.65, 0.07, 11.4), 0.85, 0.14, _mat(Color(0.04, 0.1, 0.22), 0.3, 0.7, 0.5))
	palco.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_sign(person_anchor, "PILOTO MZ", Vector3(2.65, 2.35, 11.4), Color(0.75, 0.94, 1), 54)
	var foco := SpotLight3D.new()
	foco.position = Vector3(0.4, 4.6, 8.2)
	foco.rotation_degrees = Vector3(-38, 28, 0)
	foco.light_color = Color(1, 0.88, 0.7)
	foco.light_energy = 1.6
	foco.spot_range = 12.0
	foco.spot_angle = 24.0
	person_anchor.add_child(foco)
	_apply_outfit(person_anchor, Vector3(2.65, 0.14, 11.4))
	var player := model.find_child("AnimationPlayer", true, false) as AnimationPlayer
	if player != null:
		for n in player.get_animation_list():
			if String(n).to_lower().contains("parado"):
				player.get_animation(n).loop_mode = Animation.LOOP_LINEAR
				player.play(n)
				break

func _cycle_outfit() -> void:
	outfit_index = (outfit_index + 1) % 4
	_refresh_person()
	_popup("ESTILO %d/4" % (outfit_index + 1))
	_save()

func _apply_outfit(parent: Node3D, base_pos: Vector3) -> void:
	if outfit_index == 0:
		return
	var colors := [Color(0.9, 0.12, 0.15), Color(0.05, 0.05, 0.08), Color(0.15, 0.85, 1)]
	var col: Color = colors[(outfit_index - 1) % colors.size()]
	if outfit_index == 1 or outfit_index == 3:
		_cyl(parent, base_pos + Vector3(0, 1.86, 0), 0.24, 0.16, _mat(col, 0.7))
		_box(parent, base_pos + Vector3(0, 1.8, -0.3), Vector3(0.42, 0.05, 0.3), _mat(col, 0.7))
	if outfit_index >= 2:
		_box(parent, base_pos + Vector3(0, 1.68, -0.2), Vector3(0.44, 0.11, 0.08), _mat(Color(0.02, 0.02, 0.03), 0.25, 0.4, 0.6))

func _update_people(delta: float) -> void:
	ped_cooldown = maxf(0.0, ped_cooldown - delta)
	for p in pedestrians:
		var node: Node3D = p.node
		var dir: float = p.dir
		var speed: float = p.speed
		if p.vertical:
			node.global_position.z += dir * speed * delta
			node.rotation.y = 0.0 if dir > 0.0 else PI
			if absf(node.global_position.z) > 96.0:
				p.dir = -dir
		else:
			node.global_position.x += dir * speed * delta
			node.rotation.y = PI / 2.0 if dir > 0.0 else -PI / 2.0
			if absf(node.global_position.x) > 96.0:
				p.dir = -dir
		# Pedestre desvia do carro; encostar forte chama policia.
		if state == "drive" and car != null:
			var d := node.global_position.distance_to(car.global_position)
			if d < 4.2:
				var away := node.global_position - car.global_position
				away.y = 0.0
				if away.length() > 0.05:
					node.global_position += away.normalized() * delta * 3.2
			if d < 1.7 and ped_cooldown <= 0.0 and car.speed_kmh > 18.0:
				ped_cooldown = 4.0
				_popup("QUASE ATROPELOU!")
				if life != null:
					life.add_wanted(1, "DIRECAO PERIGOSA")

func _simple_car(color: Color) -> Node3D:
	var root := Node3D.new()
	_box(root, Vector3(0, 0.48, 0), Vector3(1.82, 0.55, 4.35), _mat(color, 0.28, 0, 0.55))
	_box(root, Vector3(0, 0.86, 0.18), Vector3(1.58, 0.5, 2.05), _mat(Color(0.04, 0.07, 0.13), 0.14, 0, 0.45))
	_box(root, Vector3(0, 0.34, -2.2), Vector3(1.86, 0.34, 0.28), _mat(color.darkened(0.18), 0.35, 0, 0.5))
	for side in [-0.6, 0.6]:
		_box(root, Vector3(side, 0.58, -2.36), Vector3(0.46, 0.18, 0.07), _mat(Color(1, 0.94, 0.76), 0.3, 2.4))
		_box(root, Vector3(side, 0.62, 2.2), Vector3(0.5, 0.18, 0.07), _mat(Color(1, 0.08, 0.12), 0.3, 2.4))
	for wp in [Vector3(-0.86, 0.34, -1.42), Vector3(0.86, 0.34, -1.42), Vector3(-0.86, 0.34, 1.42), Vector3(0.86, 0.34, 1.42)]:
		var wheel := _cyl(root, wp, 0.34, 0.28, _mat(Color(0.02, 0.02, 0.025), 0.95))
		wheel.rotation_degrees = Vector3(0, 0, 90)
		var hub := _cyl(root, wp, 0.18, 0.3, _mat(Color(0.7, 0.74, 0.82), 0.3, 0, 0.8))
		hub.rotation_degrees = Vector3(0, 0, 90)
	return root

func _build_traffic() -> void:
	var colors := [Color(0.75, 0.78, 0.82), Color(0.08, 0.1, 0.14), Color(0.72, 0.08, 0.12), Color(0.08, 0.3, 0.72), Color(0.9, 0.55, 0.08), Color(0.12, 0.55, 0.35)]
	var rng := RandomNumberGenerator.new()
	rng.seed = 4242
	for i in range(14):
		var node := _traffic_car(i, colors[i % colors.size()])
		var vertical := i % 2 == 0
		var road := float(rng.randi_range(-3, 3)) * 24.0
		var dir := 1.0 if i % 4 < 2 else -1.0
		var start := rng.randf_range(-92, 92)
		var points: Array = []
		# Mao direita em circuito fechado: vai por uma faixa e volta pela
		# outra (antes voltava de re na mesma faixa, na contramao).
		if vertical:
			# Norte (-Z) na faixa leste (+2,7); sul (+Z) na faixa oeste.
			var lane := road + (2.7 if dir < 0.0 else -2.7)
			node.position = Vector3(lane, 0, start)
			points = [Vector3(road + 2.7, 0, 108), Vector3(road + 2.7, 0, -108),
				Vector3(road - 2.7, 0, -108), Vector3(road - 2.7, 0, 108)]
		else:
			# Leste (+X) na faixa sul (+2,7); oeste (-X) na faixa norte.
			var lane := road + (2.7 if dir > 0.0 else -2.7)
			node.position = Vector3(start, 0, lane)
			points = [Vector3(-108, 0, road + 2.7), Vector3(108, 0, road + 2.7),
				Vector3(108, 0, road - 2.7), Vector3(-108, 0, road - 2.7)]
		add_child(node)
		traffic.append({"node": node, "vertical": vertical, "dir": dir, "speed": rng.randf_range(7.0, 12.0)})
		world_systems.register_traffic_agent(node, points, traffic[-1].speed, true)
	# Oponentes em circuito retangular fechado via Path3D.
	var circuit := [Vector3(74.7, 0, -72), Vector3(74.7, 0, 72), Vector3(-69.3, 0, 72), Vector3(-69.3, 0, -72)]
	for i in range(5):
		var node := _traffic_car(10 + i, colors[(i + 2) % colors.size()])
		node.position = circuit[i % circuit.size()] + Vector3(float(i) * 2.5, 0, float(i) * 2.5)
		add_child(node)
		opponents.append({"node": node, "t": float(i) * 0.16, "speed": 12.5 + float(i) * 1.35})
		world_systems.register_traffic_agent(node, circuit, opponents[-1].speed, true)

func _build_showcase_cars() -> void:
	# Vitrine da garagem/lobby: carros Kenney CC0 estacionados fora da pista.
	var spots := [[6, Vector3(-7.6, 0, 21.5), 0.5], [2, Vector3(-7.6, 0, 1.5), -0.4], [7, Vector3(8.2, 0, 21.5), 2.65], [1, Vector3(8.2, 0, 1.5), -2.75]]
	for spot in spots:
		var node := _traffic_car(int(spot[0]), Color(0.8, 0.2, 0.15))
		node.position = spot[1]
		node.rotation.y = float(spot[2])
		add_child(node)
		var collider := _parked_collider(node.position, float(spot[2]))
		parked_cars.append({"node": node, "name": "Carro da vitrine", "stolen": false, "collider": collider})
	_sign(self, "VITRINE MZ", Vector3(0, 4.6, 24.5), Color(0.35, 0.9, 1), 84, PI)

func _parked_collider(pos: Vector3, rot_y: float) -> int:
	# Caixa aproximada do carro parado; entrar nele desliga a shape.
	var size := Vector3(2.3, 1.4, 4.4)
	if absf(sin(rot_y)) > 0.7:
		size = Vector3(4.4, 1.4, 2.3)
	return _add_prop_collider(Vector3(pos.x, 0.7, pos.z), size)

func _traffic_car(index: int, color: Color) -> Node3D:
	# Modelos Kenney CC0 entram quando presentes; fallback procedural mantém
	# o tráfego mesmo sem o pacote baixado.
	var paths := [
		"res://assets/kenney/car-kit/sedan.glb",
		"res://assets/kenney/car-kit/hatchback-sports.glb",
		"res://assets/kenney/car-kit/taxi.glb",
		"res://assets/kenney/car-kit/van.glb",
		"res://assets/kenney/car-kit/suv.glb",
		"res://assets/kenney/car-kit/truck.glb",
		"res://assets/kenney/car-kit/sedan-sports.glb",
		"res://assets/kenney/car-kit/suv-luxury.glb",
		"res://assets/kenney/car-kit/delivery.glb",
		"res://assets/kenney/car-kit/ambulance.glb",
	]
	var path: String = paths[index % paths.size()]
	if ResourceLoader.exists(path):
		var scene := load(path) as PackedScene
		if scene != null:
			var root := Node3D.new()
			var model := scene.instantiate() as Node3D
			model.scale = Vector3.ONE * 1.55
			model.rotation.y = PI
			root.add_child(model)
			root.set_meta("model_path", path)
			# Farol/lanterna acesos na medida do modelo: frente do GLB e
			# +Z, girado PI a frente cai em -Z na ponta medida do AABB.
			var aabb := _model_aabb(model)
			var front_z := -(aabb.position.z + aabb.size.z) * 1.55
			var rear_z := -aabb.position.z * 1.55
			var strip_w := clampf(aabb.size.x * 1.55 * 0.72, 0.9, 1.6)
			_box(root, Vector3(0, 0.62, front_z - 0.02), Vector3(strip_w, 0.17, 0.06), _mat(Color(1, 0.94, 0.76), 0.3, 2.6))
			_box(root, Vector3(0, 0.66, rear_z + 0.02), Vector3(strip_w, 0.17, 0.06), _mat(Color(1, 0.08, 0.12), 0.3, 2.6))
			return root
	return _simple_car(color)


func _build_parked_cars() -> void:
	# Carros estacionados fora das faixas de rolamento: da p/ entrar e dirigir.
	var spots := [
		[0, Vector3(30.5, 0, 31.5), 0.4, "Sedan do posto"], [2, Vector3(41.5, 0, 31.5), -0.3, "Taxi estacionado"],
		[4, Vector3(-76.0, 0, -14.0), 0.0, "SUV da orla"], [1, Vector3(-76.0, 0, 38.0), 0.0, "Hatch da orla"],
		[6, Vector3(103.5, 0, -30.0), 0.0, "Sedan industrial"], [8, Vector3(103.5, 0, 18.0), 0.0, "Van de entrega"],
		[3, Vector3(-30.0, 0, 103.5), PI / 2.0, "Van do bairro"], [5, Vector3(54.0, 0, 103.5), PI / 2.0, "Caminhao leve"],
		[7, Vector3(18.0, 0, -103.5), PI / 2.0, "SUV do centro"], [9, Vector3(-54.0, 0, -103.5), PI / 2.0, "Ambulancia"],
		[0, Vector3(8.6, 0, -20.0), 0.0, "Sedan da loja"], [1, Vector3(-8.6, 0, 44.0), PI, "Hatch da esquina"],
	]
	var colors := [Color(0.8, 0.82, 0.86), Color(0.15, 0.15, 0.2), Color(0.75, 0.12, 0.15), Color(0.12, 0.35, 0.8)]
	for i in spots.size():
		var spot: Array = spots[i]
		var node := _traffic_car(int(spot[0]), colors[i % colors.size()])
		node.position = spot[1]
		node.rotation.y = float(spot[2])
		add_child(node)
		var collider := _parked_collider(node.position, float(spot[2]))
		parked_cars.append({"node": node, "name": String(spot[3]), "stolen": false, "collider": collider})

func _build_interiors_and_zones() -> void:
	# Interior simples da garagem/oficina (visivel pela vitrine) + loja 24h.
	var base := Vector3(17.5, 0, 8.0)
	_box(self, base + Vector3(2.5, 0.35, -4.5), Vector3(5.5, 0.7, 1.1), _mat(Color(0.12, 0.3, 0.65), 0.5)) # elevador
	for i in range(4):
		_cyl(self, base + Vector3(4.8, 0.35 + float(i) * 0.62, 4.8), 0.55, 0.55, _mat(Color(0.03, 0.03, 0.04), 0.95))
	for i in range(3):
		_box(self, base + Vector3(5.6, 0.8 + float(i) * 0.85, -1.5), Vector3(0.7, 0.12, 6.0), _mat(Color(0.35, 0.22, 0.12), 0.8))
		_box(self, base + Vector3(5.6, 1.15 + float(i) * 0.85, -2.8 + float(i)), Vector3(0.55, 0.55, 0.8), _mat(Color(0.85, 0.35, 0.1), 0.6))
	_box(self, base + Vector3(3.8, 0.55, 6.2), Vector3(2.6, 0.8, 1.0), _mat(Color(0.25, 0.12, 0.35), 0.85)) # sofa
	_sign(self, "OFICINA MZ", base + Vector3(5.9, 4.6, 0), Color(1, 0.62, 0.2), 72, -PI / 2.0)
	# Loja 24h com interior: balcao, prateleiras e geladeira.
	var loja := Vector3(-17.5, 0, -8.0)
	_box(self, loja + Vector3(0, 2.6, 0), Vector3(11, 5.2, 12), facade_pbr_mat)
	buildings.append(Rect2(loja.x - 5.5, loja.z - 6, 11, 12))
	_box(self, loja + Vector3(5.65, 1.8, 0), Vector3(0.25, 3.6, 10), _mat(Color(0.65, 0.88, 1), 0.08, 1.0, 0.5))
	_sign(self, "LOJA 24H", loja + Vector3(5.95, 4.5, 0), Color(0.3, 1, 0.55), 96, PI / 2.0)
	_box(self, loja + Vector3(3.6, 0.65, 2.5), Vector3(1.0, 1.3, 4.5), _mat(Color(0.9, 0.88, 0.84), 0.5)) # balcao
	for i in range(3):
		_box(self, loja + Vector3(-3.5, 0.8 + float(i) * 0.8, -2.0), Vector3(4.5, 0.12, 0.8), _mat(Color(0.4, 0.28, 0.16), 0.8))
		for j in range(4):
			_box(self, loja + Vector3(-5.0 + float(j) * 1.05, 1.15 + float(i) * 0.8, -2.0), Vector3(0.55, 0.6, 0.55), _mat(Color(0.2 + 0.18 * float(j), 0.65, 0.3), 0.6))
	_box(self, loja + Vector3(-4.2, 1.15, 3.8), Vector3(1.4, 2.3, 1.0), _mat(Color(0.75, 0.92, 1), 0.2, 0.7)) # geladeira
	# Zonas interativas com anel luminoso no chao.
	var zones := [
		{"name": "GARAGEM / TUNING", "pos": Vector3(9.5, 0, 8), "r": 7.0, "action": "garage"},
		{"name": "OFICINA: REPARO $800", "pos": Vector3(9.5, 0, 16), "r": 6.0, "action": "repair"},
		{"name": "POSTO ZERO: TANQUE+REPARO $500", "pos": Vector3(36, 0, 32), "r": 8.0, "action": "fuel"},
		{"name": "LOJA 24H: LANCHE+NITRO $150", "pos": Vector3(-10.5, 0, -8), "r": 6.5, "action": "shop"},
		{"name": "ENCONTRO DO PIER", "pos": Vector3(-84, 0, 24), "r": 8.0, "action": "meet"},
	]
	for z in zones:
		interact_zones.append(z)
		var ring := _cyl(self, Vector3(z["pos"].x, 0.12, z["pos"].z), float(z["r"]) * 0.55, 0.06, _mat(Color(0.15, 0.85, 1, 0.35), 0.1, 1.2))
		ring.material_override.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		ring.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		_sign(self, String(z["name"]), Vector3(z["pos"].x, 3.4, z["pos"].z), Color(0.75, 0.94, 1), 52)

func _update_context(_delta: float) -> void:
	if interact_button == null:
		return
	current_context = {}
	var label := ""
	if state == "drive" and car != null and car.speed_kmh < 30.0:
		current_context = {"kind": "exit"}
		label = "SAIR DO CARRO"
	elif state == "walk" and walker != null:
		var wp := walker.global_position
		if wp.distance_to(car.global_position) < 4.4:
			current_context = {"kind": "own"}
			label = "ENTRAR NO SEU CARRO"
		else:
			for entry in parked_cars:
				var node: Node3D = entry["node"]
				if is_instance_valid(node) and node.visible and wp.distance_to(node.global_position) < 4.4:
					current_context = {"kind": "parked", "entry": entry}
					label = "ENTRAR: " + String(entry["name"]).to_upper()
					break
			if label == "":
				for entry in traffic:
					var node2: Node3D = entry["node"]
					if is_instance_valid(node2) and node2.visible and wp.distance_to(node2.global_position) < 4.2:
						current_context = {"kind": "traffic", "entry": entry}
						label = "PEGAR CARRO DO TRANSITO"
						break
			if label == "":
				for z in interact_zones:
					if wp.distance_to(z["pos"]) < float(z["r"]):
						current_context = {"kind": "zone", "zone": z}
						label = String(z["name"])
						break
	# Zonas tambem de carro, parado/devagar.
	if label == "" and state == "drive" and car != null and car.speed_kmh < 22.0:
		for z in interact_zones:
			if car.global_position.distance_to(z["pos"]) < float(z["r"]):
				current_context = {"kind": "zone", "zone": z}
				label = String(z["name"])
				break
	interact_button.visible = label != ""
	if label != "" and label != last_interact_text:
		last_interact_text = label
		interact_button.text = label
	if label != "" and Input.is_action_just_pressed("mz_interact"):
		_do_interact()

func _do_interact() -> void:
	if current_context.is_empty():
		return
	match String(current_context.get("kind", "")):
		"exit":
			if car.speed_kmh > 12.0:
				_popup("PARE O CARRO P/ SAIR")
				return
			_set_state("walk")
		"own":
			walker.visible = false
			_set_state("drive")
			_popup("DE VOLTA AO VOLANTE")
		"parked", "traffic":
			_enter_other_car(current_context["entry"], String(current_context["kind"]) == "traffic")
		"zone":
			_use_zone(current_context["zone"])

func _enter_other_car(entry: Dictionary, from_traffic: bool) -> void:
	var node: Node3D = entry["node"]
	if node == null or not is_instance_valid(node):
		return
	var path := String(node.get_meta("model_path", ""))
	car.reset_car(Transform3D(Basis(Vector3.UP, node.rotation.y), node.global_position + Vector3(0, 0.14, 0)))
	if path != "":
		_apply_car_model_path(path, 1.55, -0.1)
	if entry.has("collider"):
		var idx := int(entry["collider"])
		if idx >= 0 and idx < prop_colliders.size() and prop_colliders[idx].size() >= 3:
			(prop_colliders[idx][2] as CollisionShape3D).set_deferred("disabled", true)
	if from_traffic:
		traffic.erase(entry)
		if world_systems != null and world_systems.has_method("remove_traffic_agent"):
			world_systems.remove_traffic_agent(node)
		if life != null:
			life.add_wanted(1, "ROUBO DE CARRO")
		_popup("CARRO PEGO! POLICIA DE OLHO")
	else:
		_popup("DIRIGINDO: " + String(entry.get("name", "carro")).to_upper())
	node.visible = false
	if not from_traffic:
		parked_cars.erase(entry)
	walker.visible = false
	_set_state("drive")

func _use_zone(z: Dictionary) -> void:
	match String(z["action"]):
		"garage":
			_set_state("garage")
		"repair":
			if credits < 800:
				_popup("SEM CREDITOS P/ REPARO")
				return
			credits -= 800
			world_systems.repair_and_refuel()
			_popup("OFICINA: CARRO REPARADO")
		"fuel":
			if credits < 500:
				_popup("SEM CREDITOS P/ POSTO")
				return
			credits -= 500
			world_systems.repair_and_refuel()
			_popup("POSTO ZERO: TANQUE CHEIO")
		"shop":
			if credits < 150:
				_popup("SEM CREDITOS")
				return
			credits -= 150
			xp += 10
			car.refill_nitro()
			_popup("LANCHE + NITRO CHEIO")
		"meet":
			if meet_cooldown > 0.0:
				_popup("ENCONTRO JA PREMIADO: VOLTE DEPOIS")
				return
			meet_cooldown = 90.0
			credits += 400
			xp += 20
			_popup("ENCONTRO DO PIER +$400")
	_beep()
	_refresh_profile()
	_save()

func _apply_car_model_path(path: String, scale_value: float, y: float) -> void:
	var old := visual_root.get_node_or_null("CarModel")
	if old != null:
		visual_root.remove_child(old)
		old.queue_free()
	var scene := load(path) as PackedScene
	if scene == null:
		return
	var model := scene.instantiate() as Node3D
	model.name = "CarModel"
	model.scale = Vector3.ONE * scale_value
	model.position = Vector3(0, y, 0)
	model.rotation.y = PI
	visual_root.add_child(model)
	visual_root.move_child(model, 0)
	_sync_car_addons(path)
	if tuning != null:
		tuning.refresh_paint_materials()

func _sync_car_addons(path: String) -> void:
	# Placa/neon/farois em caixa e rodas procedurais sao do Kaze. Modelo
	# Kenney ja tem rodas proprias: mostrar os dois duplicava as rodas e
	# deixava placa/farol flutuando fora da carroceria.
	var is_kaze := path.contains("kaze")
	for node in car_addon_nodes:
		if is_instance_valid(node):
			(node as Node3D).visible = is_kaze
	for spinner in wheel_spinners:
		var pivot := (spinner as Node).get_parent() as Node3D
		if pivot != null:
			pivot.visible = is_kaze

func _update_damage_visual(_delta: float) -> void:
	if damage_smoke == null or world_systems == null:
		return
	var dmg: float = world_systems.damage
	damage_smoke.emitting = dmg > 32.0
	damage_smoke.amount_ratio = clampf((dmg - 32.0) / 68.0, 0.0, 1.0)
	if dent_mesh != null:
		dent_mesh.visible = dmg > 18.0
		var k := clampf(dmg / 100.0, 0.0, 1.0)
		dent_mesh.scale = Vector3(1.0, 0.4 + k, 0.5 + k)
		dent_mesh.rotation.z = k * 0.16

func _build_damage_visual() -> void:
	damage_smoke = GPUParticles3D.new()
	damage_smoke.position = Vector3(0, 0.85, -1.9)
	damage_smoke.amount = 42
	damage_smoke.lifetime = 1.15
	damage_smoke.emitting = false
	var proc := ParticleProcessMaterial.new()
	proc.direction = Vector3(0, 1, 0.25)
	proc.spread = 16.0
	proc.initial_velocity_min = 1.6
	proc.initial_velocity_max = 3.2
	proc.gravity = Vector3(0, 1.4, 0)
	proc.scale_min = 0.55
	proc.scale_max = 1.25
	proc.color = Color(0.16, 0.16, 0.18, 0.55)
	damage_smoke.process_material = proc
	var puff := SphereMesh.new()
	puff.radius = 0.3
	puff.height = 0.6
	var pm := StandardMaterial3D.new()
	pm.albedo_color = Color(0.16, 0.16, 0.18, 0.5)
	pm.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	puff.material = pm
	damage_smoke.draw_pass_1 = puff
	damage_smoke.visibility_aabb = AABB(Vector3(-4, -2, -4), Vector3(8, 8, 8))
	car.add_child(damage_smoke)
	dent_mesh = _box(visual_root, Vector3(0.35, 0.62, -2.18), Vector3(1.15, 0.34, 0.22), _mat(Color(0.05, 0.05, 0.07), 0.92))
	dent_mesh.visible = false

func _build_checkpoint() -> void:
	checkpoint_node = Node3D.new()
	checkpoint_node.visible = false
	add_child(checkpoint_node)

func _make_wav(kind: String) -> AudioStreamWAV:
	var rate := 22050
	var frames := rate
	var data := PackedByteArray()
	data.resize(frames)
	var rng := RandomNumberGenerator.new()
	rng.seed = 99
	for i in frames:
		var t := float(i) / float(rate)
		var v := 0.0
		if kind == "engine":
			v = sin(TAU * 55.0 * t) * 0.55 + sin(TAU * 110.0 * t) * 0.3 + sin(TAU * 165.0 * t) * 0.15
		elif kind == "drift":
			v = rng.randf_range(-0.65, 0.65)
		else:
			v = sin(TAU * 880.0 * t) * exp(-t * 5.0)
		data[i] = int(clampf(128.0 + v * 82.0, 0.0, 255.0))
	var wav := AudioStreamWAV.new()
	wav.format = AudioStreamWAV.FORMAT_8_BITS
	wav.mix_rate = rate
	wav.data = data
	wav.loop_mode = AudioStreamWAV.LOOP_FORWARD if kind != "beep" else AudioStreamWAV.LOOP_DISABLED
	wav.loop_end = frames
	return wav

func _build_audio() -> void:
	beep_player = AudioStreamPlayer.new()
	beep_player.stream = _make_wav("beep")
	beep_player.volume_db = -8.0
	add_child(beep_player)
	radio_player = AudioStreamPlayer.new()
	radio_player.volume_db = -17.0
	add_child(radio_player)
	_play_radio()

const RADIO_NAMES := ["RADIO OFF", "FUNK MZ 101.5", "NOITE FM 98.7", "DRIFT RADIO 107.3"]

func _cycle_radio() -> void:
	radio_station = (radio_station + 1) % RADIO_NAMES.size()
	_play_radio()
	_popup(RADIO_NAMES[radio_station])
	_save()

func _play_radio() -> void:
	if radio_player == null:
		return
	if radio_station <= 0:
		radio_player.stop()
		return
	radio_player.stream = _make_radio_wav(radio_station)
	radio_player.play()

func _make_radio_wav(station: int) -> AudioStreamWAV:
	# Musica propria gerada por codigo: baixo, acorde e chimbal em loop.
	var rate := 22050
	var seconds := 8
	var frames := rate * seconds
	var data := PackedByteArray()
	data.resize(frames)
	var roots := [55.0, 65.41, 49.0]
	var root_f: float = roots[(station - 1) % roots.size()]
	var chords := [[0, 3, 7], [0, 4, 7], [0, 3, 10], [0, 5, 7]]
	var chord_freqs: Array = []
	for chord in chords:
		var freqs: Array[float] = []
		for semi in chord:
			freqs.append(root_f * 4.0 * pow(2.0, float(semi) / 12.0))
		chord_freqs.append(freqs)
	var rng := RandomNumberGenerator.new()
	rng.seed = 1000 + station
	for i in frames:
		var t := float(i) / float(rate)
		var bar := int(t / 2.0) % 4
		var beat := fmod(t, 0.5)
		var v := 0.0
		# Baixo pulsante.
		v += sin(TAU * root_f * t) * 0.42 * exp(-beat * 3.0)
		v += sin(TAU * root_f * 2.0 * t) * 0.16
		# Acorde suave (frequencias pre-calculadas fora do loop).
		for f in chord_freqs[bar]:
			v += sin(TAU * f * t) * 0.11
		# Bumbo e chimbal sinteticos.
		if beat < 0.12:
			v += sin(TAU * 58.0 * beat) * 0.5 * exp(-beat * 26.0)
		var hat := fmod(t + 0.25, 0.5)
		if hat < 0.045:
			v += rng.randf_range(-0.22, 0.22) * exp(-hat * 60.0)
		data[i] = int(clampf(128.0 + v * 76.0, 0.0, 255.0))
	var wav := AudioStreamWAV.new()
	wav.format = AudioStreamWAV.FORMAT_8_BITS
	wav.mix_rate = rate
	wav.data = data
	wav.loop_mode = AudioStreamWAV.LOOP_FORWARD
	wav.loop_end = frames
	return wav

func _beep() -> void:
	if beep_player != null:
		beep_player.play()

# ------------------------------------------------------------------ UI
func _place(c: Control, al: float, at: float, ar: float, ab: float, ol: float, ot: float, orr: float, ob: float) -> void:
	c.anchor_left = al
	c.anchor_top = at
	c.anchor_right = ar
	c.anchor_bottom = ab
	c.offset_left = ol
	c.offset_top = ot
	c.offset_right = orr
	c.offset_bottom = ob

func _style(bg: Color, border: Color, radius := 14, width := 2) -> StyleBoxFlat:
	var s := StyleBoxFlat.new()
	s.bg_color = bg
	s.border_color = border
	s.set_border_width_all(width)
	s.set_corner_radius_all(radius)
	s.content_margin_left = 16
	s.content_margin_right = 16
	s.content_margin_top = 10
	s.content_margin_bottom = 10
	s.shadow_size = 8
	s.shadow_color = Color(0, 0, 0, 0.45)
	return s

func _ui_button(parent: Control, text: String, font_size := 28) -> Button:
	var b := Button.new()
	b.text = text
	b.custom_minimum_size = Vector2(0, 50)
	b.add_theme_font_size_override("font_size", font_size)
	b.add_theme_color_override("font_color", Color.WHITE)
	b.add_theme_stylebox_override("normal", _style(Color(0.015, 0.12, 0.3, 0.88), Color(0.15, 0.75, 1, 0.95)))
	b.add_theme_stylebox_override("hover", _style(Color(0.03, 0.25, 0.55, 0.94), Color(0.45, 0.9, 1)))
	b.add_theme_stylebox_override("pressed", _style(Color(0.9, 0.42, 0.05, 0.95), Color(1, 0.8, 0.35)))
	parent.add_child(b)
	return b

func _panel(parent: Control, title: String) -> VBoxContainer:
	var panel := PanelContainer.new()
	panel.add_theme_stylebox_override("panel", _style(Color(0.01, 0.05, 0.13, 0.9), Color(0.15, 0.7, 1, 0.9), 18, 2))
	_place(panel, 0, 0.5, 0, 0.5, 28, -492, 392, 492)
	parent.add_child(panel)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 9)
	panel.add_child(box)
	var label := Label.new()
	label.text = title
	label.add_theme_font_size_override("font_size", 34)
	label.add_theme_color_override("font_color", Color(0.75, 0.94, 1))
	box.add_child(label)
	return box

func _build_ui() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	var root := Control.new()
	root.set_anchors_preset(Control.PRESET_FULL_RECT)
	root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	layer.add_child(root)
	# Perfil topo direito.
	profile_label = Label.new()
	profile_label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	profile_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	profile_label.add_theme_font_size_override("font_size", 25)
	profile_label.add_theme_color_override("font_color", Color.WHITE)
	profile_label.add_theme_color_override("font_outline_color", Color(0.01, 0.04, 0.1, 0.95))
	profile_label.add_theme_constant_override("outline_size", 8)
	_place(profile_label, 1, 0, 1, 0, -430, 128, -28, 214)
	root.add_child(profile_label)
	objective_label = Label.new()
	objective_label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	objective_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	objective_label.add_theme_font_size_override("font_size", 24)
	objective_label.add_theme_color_override("font_color", Color(0.88, 0.96, 1))
	objective_label.add_theme_color_override("font_outline_color", Color(0.01, 0.04, 0.1, 0.95))
	objective_label.add_theme_constant_override("outline_size", 8)
	_place(objective_label, 0.5, 0, 0.5, 0, -460, 10, 460, 88)
	root.add_child(objective_label)
	popup_label = Label.new()
	popup_label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	popup_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	popup_label.add_theme_font_size_override("font_size", 46)
	popup_label.add_theme_color_override("font_color", Color(1, 0.78, 0.25))
	_place(popup_label, 0.5, 0.6, 0.5, 0.6, -420, 0, 420, 70)
	root.add_child(popup_label)
	interact_button = Button.new()
	interact_button.visible = false
	interact_button.add_theme_font_size_override("font_size", 30)
	interact_button.add_theme_stylebox_override("normal", _style(Color(0.02, 0.32, 0.62, 0.92), Color(0.35, 0.9, 1), 16, 2))
	interact_button.add_theme_stylebox_override("pressed", _style(Color(0.95, 0.45, 0.05, 0.95), Color(1, 0.85, 0.4), 16, 2))
	_place(interact_button, 0.5, 1, 0.5, 1, -300, -150, 300, -92)
	interact_button.pressed.connect(_do_interact)
	root.add_child(interact_button)
	# Lobby esquerdo igual ao padrao da imagem.
	lobby_ui = Control.new()
	lobby_ui.set_anchors_preset(Control.PRESET_FULL_RECT)
	lobby_ui.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(lobby_ui)
	var lobby_box := _panel(lobby_ui, "MARGINAL ZERO: NOITE SEM LEI")
	var street := Label.new()
	street.text = "Av. Marginal Leste\nMundo aberto - Drift - 24h"
	street.add_theme_font_size_override("font_size", 21)
	street.add_theme_color_override("font_color", Color(0.78, 0.9, 1))
	lobby_box.add_child(street)
	_ui_button(lobby_box, ">  CONTINUAR", 32).pressed.connect(func(): _start_drive(false))
	_ui_button(lobby_box, "GARAGEM").pressed.connect(func(): _set_state("garage"))
	_ui_button(lobby_box, "PERSONAGEM").pressed.connect(func(): _set_state("person"))
	_ui_button(lobby_box, "CORRIDA").pressed.connect(func(): _start_drive(true))
	_ui_button(lobby_box, "MAPA DA CIDADE").pressed.connect(func(): map_ui.visible = true)
	_ui_button(lobby_box, "MISSOES / POLICIA", 24).pressed.connect(func(): _start_drive(false))
	_ui_button(lobby_box, "ANDAR NA CIDADE", 24).pressed.connect(func(): _set_state("walk"))
	_ui_button(lobby_box, "CHUVA ON/OFF", 24).pressed.connect(func(): _popup("CHUVA LIGADA" if life.toggle_rain() else "CHUVA DESLIGADA"))
	_ui_button(lobby_box, "MODO FOTO", 24).pressed.connect(_photo_mode)
	_ui_button(lobby_box, "REPLAY DO DRIFT", 24).pressed.connect(func(): _popup("REPLAY LIGADO" if life.toggle_replay() else "SEM REPLAY: DIRIJA PRIMEIRO"))
	_ui_button(lobby_box, "RADIO (R)", 24).pressed.connect(_cycle_radio)
	_ui_button(lobby_box, "TAXI / ENTREGA / ILEGAL", 24).pressed.connect(func(): _start_drive(false))
	var chat := Label.new()
	chat.text = "[BR] driftzeiro: bora pro encontro?"
	chat.add_theme_font_size_override("font_size", 19)
	chat.add_theme_color_override("font_color", Color(0.8, 0.92, 1))
	lobby_box.add_child(chat)
	# Garagem.
	garage_ui = Control.new()
	garage_ui.set_anchors_preset(Control.PRESET_FULL_RECT)
	garage_ui.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(garage_ui)
	var garage_box := _panel(garage_ui, "GARAGEM / LOBBY")
	garage_label = Label.new()
	garage_label.add_theme_font_size_override("font_size", 21)
	garage_label.add_theme_color_override("font_color", Color(0.85, 0.94, 1))
	garage_box.add_child(garage_label)
	_ui_button(garage_box, "PINTURA / NEON", 24).pressed.connect(func(): _buy("paint"))
	_ui_button(garage_box, "MOTOR +", 24).pressed.connect(func(): _buy("engine"))
	_ui_button(garage_box, "TURBO +", 24).pressed.connect(func(): _buy("turbo"))
	_ui_button(garage_box, "CAMBIO +", 24).pressed.connect(func(): _buy("transmission"))
	_ui_button(garage_box, "FREIOS +", 24).pressed.connect(func(): _buy("brake"))
	_ui_button(garage_box, "ALIVIO DE PESO +", 24).pressed.connect(func(): _buy("weight"))
	_ui_button(garage_box, "PNEUS DRIFT +", 24).pressed.connect(func(): _buy("tire"))
	_ui_button(garage_box, "NITRO +", 24).pressed.connect(func(): _buy("nitro"))
	_ui_button(garage_box, "COMPRAR / TROCAR CARRO", 24).pressed.connect(_cycle_car)
	_ui_button(garage_box, "PARA A CIDADE", 28).pressed.connect(func(): _start_drive(false))
	_ui_button(garage_box, "VOLTAR", 24).pressed.connect(func(): _set_state("lobby"))
	_build_tuning_panel(garage_ui)
	# Personagem.
	person_ui = Control.new()
	person_ui.set_anchors_preset(Control.PRESET_FULL_RECT)
	person_ui.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(person_ui)
	var person_box := _panel(person_ui, "SEUS PERSONAGENS")
	var pinfo := Label.new()
	pinfo.text = "Piloto ao lado do carro.\nTroque e veja na hora."
	pinfo.add_theme_font_size_override("font_size", 21)
	pinfo.add_theme_color_override("font_color", Color(0.85, 0.94, 1))
	person_box.add_child(pinfo)
	_ui_button(person_box, "MASCULINO").pressed.connect(func(): _set_character(0))
	_ui_button(person_box, "FEMININO").pressed.connect(func(): _set_character(1))
	_ui_button(person_box, "MECANICO").pressed.connect(func(): _set_character(2))
	_ui_button(person_box, "ROUPA ROSA").pressed.connect(func(): _set_character(3))
	_ui_button(person_box, "BONE VERMELHO").pressed.connect(func(): _set_character(4))
	_ui_button(person_box, "BONE / OCULOS / ESTILO").pressed.connect(_cycle_outfit)
	_ui_button(person_box, "VOLTAR").pressed.connect(func(): _set_state("lobby"))
	# Mapa grande da cidade (distritos e objetivo).
	map_ui = Control.new()
	map_ui.set_anchors_preset(Control.PRESET_FULL_RECT)
	map_ui.mouse_filter = Control.MOUSE_FILTER_IGNORE
	map_ui.visible = false
	root.add_child(map_ui)
	var map_panel := PanelContainer.new()
	map_panel.add_theme_stylebox_override("panel", _style(Color(0.01, 0.05, 0.13, 0.94), Color(0.15, 0.7, 1, 0.95), 18, 2))
	_place(map_panel, 0.5, 0.5, 0.5, 0.5, -430, -330, 430, 330)
	map_ui.add_child(map_panel)
	var map_box := VBoxContainer.new()
	map_box.add_theme_constant_override("separation", 12)
	map_panel.add_child(map_box)
	var map_title := Label.new()
	map_title.text = "MAPA - NOITE SEM LEI"
	map_title.add_theme_font_size_override("font_size", 36)
	map_title.add_theme_color_override("font_color", Color(0.75, 0.94, 1))
	map_box.add_child(map_title)
	var map_text := Label.new()
	map_text.text = "NORTE: Centro alto + viaduto + colinas MARGINAL\nOESTE: Orla, marina, Pier Marginal e avenida costeira\nLESTE: Distrito industrial + avenida anelar\nSUL: Bairro residencial + avenida anelar\nCENTRO: Garagem/Oficina, Loja 24H, posto Zero\n\nMARCADORES: missao laranja, zonas ciano no chao.\nA pe: entre em carros estacionados/transito (F).\nTaxi, entrega, historia e corrida ilegal nas missoes.\nRadio propria no R. Policia sobe com roubo/radar."
	map_text.add_theme_font_size_override("font_size", 25)
	map_text.add_theme_color_override("font_color", Color(0.88, 0.95, 1))
	map_box.add_child(map_text)
	_ui_button(map_box, "FECHAR MAPA", 28).pressed.connect(func(): map_ui.visible = false)
	# Pausa: continua de onde parou, sem teleportar o carro p/ o lobby.
	pause_ui = Control.new()
	pause_ui.set_anchors_preset(Control.PRESET_FULL_RECT)
	pause_ui.mouse_filter = Control.MOUSE_FILTER_IGNORE
	pause_ui.visible = false
	root.add_child(pause_ui)
	var pause_panel := PanelContainer.new()
	pause_panel.add_theme_stylebox_override("panel", _style(Color(0.01, 0.05, 0.13, 0.94), Color(0.15, 0.7, 1, 0.95), 18, 2))
	_place(pause_panel, 0.5, 0.5, 0.5, 0.5, -260, -240, 260, 240)
	pause_ui.add_child(pause_panel)
	var pause_box := VBoxContainer.new()
	pause_box.add_theme_constant_override("separation", 12)
	pause_panel.add_child(pause_box)
	var pause_title := Label.new()
	pause_title.text = "PAUSADO"
	pause_title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	pause_title.add_theme_font_size_override("font_size", 40)
	pause_title.add_theme_color_override("font_color", Color(0.75, 0.94, 1))
	pause_box.add_child(pause_title)
	_ui_button(pause_box, ">  CONTINUAR", 32).pressed.connect(func(): _set_state(pre_pause_state))
	_ui_button(pause_box, "GARAGEM", 26).pressed.connect(func(): _set_state("garage"))
	_ui_button(pause_box, "LOBBY", 26).pressed.connect(func(): _set_state("lobby"))
	_refresh_profile()
	_refresh_garage()

func _build_tuning_panel(parent: Control) -> void:
	var panel := PanelContainer.new()
	panel.add_theme_stylebox_override("panel", _style(Color(0.01, 0.05, 0.13, 0.88), Color(0.15, 0.7, 1, 0.9), 18, 2))
	_place(panel, 1, 0.5, 1, 0.5, -412, -430, -28, 430)
	parent.add_child(panel)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 7)
	panel.add_child(box)
	var title := Label.new()
	title.text = "SETUP / VISUAL"
	title.add_theme_font_size_override("font_size", 30)
	title.add_theme_color_override("font_color", Color(0.75, 0.94, 1))
	box.add_child(title)
	_ui_button(box, "BODY KIT", 22).pressed.connect(func(): _buy("bodykit"))
	_ui_button(box, "RODAS", 22).pressed.connect(func(): _buy("wheel"))
	_ui_button(box, "TRACAO RWD/FWD/AWD", 22).pressed.connect(func(): _buy("drivetrain"))
	_ui_button(box, "FAROL ON/OFF", 22).pressed.connect(func(): _buy("lights"))
	_ui_button(box, "NEON ON/OFF", 22).pressed.connect(func(): _buy("neon"))
	_ui_button(box, "FOCO CARRO/PILOTO", 22).pressed.connect(func(): tuning.cycle_focus())
	_garage_slider(box, "Altura", "ride_height", -0.06, 0.10, 0.01)
	_garage_slider(box, "Molas", "spring_stiffness", 0.5, 2.0, 0.05)
	_garage_slider(box, "Cambagem", "camber", -5.0, 1.0, 0.25)
	_garage_slider(box, "Aderencia", "grip", 0.7, 1.4, 0.05)
	_garage_slider(box, "Offset rodas", "wheel_offset", 0.0, 0.06, 0.01)
	_garage_slider(box, "Relacao final", "final_drive", 0.8, 1.3, 0.05)

func _garage_slider(parent: Control, label_text: String, key: String, min_v: float, max_v: float, step: float) -> void:
	var label := Label.new()
	label.text = label_text
	label.add_theme_font_size_override("font_size", 19)
	label.add_theme_color_override("font_color", Color(0.85, 0.94, 1))
	parent.add_child(label)
	var slider := HSlider.new()
	slider.min_value = min_v
	slider.max_value = max_v
	slider.step = step
	slider.custom_minimum_size = Vector2(0, 30)
	slider.value_changed.connect(func(value: float) -> void:
		if not refreshing_sliders:
			tuning.set_slider_value(key, value))
	slider.drag_ended.connect(func(_changed: bool) -> void: tuning.save_setup())
	parent.add_child(slider)
	garage_sliders[key] = slider

func _set_touch(action: String, pressed: bool) -> void:
	if touch.has(action):
		touch[action] = pressed

func _set_state(next: String) -> void:
	var previous := state
	state = next
	if map_ui != null:
		map_ui.visible = false
	lobby_ui.visible = next == "lobby"
	garage_ui.visible = next == "garage"
	person_ui.visible = next == "person"
	if pause_ui != null:
		pause_ui.visible = next == "pause"
	hud.set_drive_visible(next == "drive" or next == "walk")
	for k in touch.keys():
		touch[k] = false
	if next == "pause":
		# Congela sem mover o carro; CONTINUAR devolve a velocidade.
		pause_velocity = car.linear_velocity
		car.set_drive_enabled(false)
		car.freeze = true
		audio_vfx.set_active(false)
		camera.set_active(false)
		camera.current = true # quadro parado atras do painel
	elif next == "walk":
		tuning.set_garage_camera_active(false)
		car.set_drive_enabled(false)
		car.freeze = true
		camera.set_active(false)
		camera.current = true
		audio_vfx.set_active(false)
		if walker != null:
			walker.visible = true
			if previous != "pause": # voltar da pausa nao teleporta o piloto
				walker.global_position = car.global_position + Vector3(2.4, 0.14, 0)
		_popup("ANDANDO: GAS ANDA, SETAS VIRAM")
	elif next == "drive":
		tuning.set_garage_camera_active(false)
		var resuming := previous == "pause"
		car.freeze = false
		car.sleeping = false
		car.set_drive_enabled(true)
		if resuming:
			car.linear_velocity = pause_velocity
		camera.reset_view()
		camera.set_active(true)
		camera.snap_to_target()
		audio_vfx.set_active(true)
	else:
		if walker != null:
			walker.visible = false
		camera.set_active(false)
		camera.current = true # camera manual do lobby/garagem segue ativa
		audio_vfx.set_active(false)
		car.set_drive_enabled(false)
		car.reset_car(Transform3D(Basis.IDENTITY, Vector3(0, 0.14, 10)))
		car.freeze = true
		heading = 0.0
		velocity = Vector3.ZERO
		if next == "lobby":
			tuning.set_garage_camera_active(false)
			_refresh_person()
	_refresh_profile()
	_refresh_garage()

func _start_drive(race: bool) -> void:
	race_mode = race
	race_time = 0.0
	if race:
		checkpoint_index = 0
		world_systems.set_active_checkpoint(0)
	_set_state("drive")
	_popup("CORRIDA: SIGA OS CHECKPOINTS" if race else "MUNDO ABERTO")

func _buy(kind: String) -> void:
	var costs := {"paint": 600, "engine": 1800, "turbo": 2200, "transmission": 1400, "brake": 1200, "weight": 1600, "tire": 1200, "nitro": 1000, "bodykit": 900, "wheel": 700}
	var cost := int(costs.get(kind, 0))
	if kind in ["engine", "turbo", "transmission", "brake", "weight", "tire", "nitro"]:
		cost += tuning.get_level(kind) * 900
	if credits < cost:
		_popup("SEM CREDITOS")
		return
	var applied := true
	match kind:
		"paint": tuning.cycle_paint()
		"bodykit": tuning.cycle_bodykit()
		"wheel": tuning.cycle_wheel_style()
		"drivetrain":
			var order := ["RWD", "FWD", "AWD"]
			tuning.set_drivetrain(order[(order.find(tuning.drivetrain) + 1) % order.size()])
			_popup("TRACAO " + tuning.drivetrain)
		"lights": _popup("FAROL LIGADO" if tuning.toggle_headlights() else "FAROL DESLIGADO")
		"neon": _popup("NEON LIGADO" if tuning.toggle_neon() else "NEON DESLIGADO")
		_: applied = tuning.upgrade(kind)
	if not applied:
		_popup("MAXIMO")
		return
	credits -= cost
	_sync_levels_from_tuning()
	if cost > 0:
		_popup("MELHORIA APLICADA")
	_beep()
	_refresh_profile()
	_refresh_garage()
	_save()

func _set_character(index: int) -> void:
	character_index = index
	_refresh_person()
	_popup("PERSONAGEM TROCADO")
	_save()

func _refresh_profile() -> void:
	if profile_label != null:
		profile_label.text = "junior9yz   NV. %d  REP %d\n$ %s    XP %d/500" % [level, (life.missions_done * 120 if life != null else 0) + level * 50, _money(credits), xp]

func _refresh_garage() -> void:
	if garage_label != null and tuning != null:
		garage_label.text = "%s  %s
Motor %d Turbo %d Cambio %d
Freio %d Peso %d Pneus %d Nitro %d
Creditos $%s - sem paywall" % [String(_car_entry(selected_car)["name"]), tuning.drivetrain, tuning.engine_level, tuning.turbo_level, tuning.transmission_level, tuning.brake_level, tuning.weight_level, tuning.tire_level, tuning.nitro_level, _money(credits)]
	refreshing_sliders = true
	for key in garage_sliders:
		if tuning != null:
			garage_sliders[key].value = tuning.get_slider_value(key)
	refreshing_sliders = false

func _money(value: int) -> String:
	var sign_text := "-" if value < 0 else ""
	var s := str(absi(value))
	var out := ""
	while s.length() > 3:
		out = "." + s.right(3) + out
		s = s.left(s.length() - 3)
	return sign_text + s + out

func _popup(text: String) -> void:
	if popup_label != null:
		popup_label.text = text
		popup_label.modulate.a = 1.0

func _load_save() -> void:
	# Progresso offline em JSON (creditos, carros, personagem, nivel).
	if FileAccess.file_exists("user://marginal-zero.json"):
		var parsed: Variant = JSON.parse_string(FileAccess.get_file_as_string("user://marginal-zero.json"))
		if parsed is Dictionary:
			credits = int(parsed.get("creditos", credits))
			xp = int(parsed.get("xp", xp))
			level = int(parsed.get("nivel", level))
			character_index = clampi(int(parsed.get("personagem", character_index)), 0, PEOPLE.size() - 1)
			selected_car = String(parsed.get("carro", selected_car))
			if _car_entry(selected_car)["id"] != selected_car:
				selected_car = "kaze"
			radio_station = clampi(int(parsed.get("radio", 0)), 0, RADIO_NAMES.size() - 1)
			outfit_index = clampi(int(parsed.get("estilo", 0)), 0, 3)
			var owned: Variant = parsed.get("carros", owned_cars)
			if owned is Array and not owned.is_empty():
				owned_cars = owned
			return
	var cfg := ConfigFile.new()
	if cfg.load("user://marginal-zero.cfg") == OK:
		credits = int(cfg.get_value("jogo", "creditos", credits))
		xp = int(cfg.get_value("jogo", "xp", xp))
		level = int(cfg.get_value("jogo", "nivel", level))
		engine_level = int(cfg.get_value("jogo", "motor", 0))
		tire_level = int(cfg.get_value("jogo", "pneus", 0))
		nitro_level = int(cfg.get_value("jogo", "nitro", 0))
		paint_index = int(cfg.get_value("jogo", "neon", 0))
		character_index = int(cfg.get_value("jogo", "personagem", 0))

func _save() -> void:
	var cfg := ConfigFile.new()
	cfg.set_value("jogo", "creditos", credits)
	cfg.set_value("jogo", "xp", xp)
	cfg.set_value("jogo", "nivel", level)
	cfg.set_value("jogo", "motor", engine_level)
	cfg.set_value("jogo", "pneus", tire_level)
	cfg.set_value("jogo", "nitro", nitro_level)
	cfg.set_value("jogo", "neon", paint_index)
	cfg.set_value("jogo", "personagem", character_index)
	cfg.save("user://marginal-zero.cfg")
	var data := {"creditos": credits, "xp": xp, "nivel": level, "personagem": character_index,
		"carro": selected_car, "carros": owned_cars,
		"missoes": life.missions_done if life != null else 0,
		"radio": radio_station, "estilo": outfit_index, "nome": GAME_NAME}
	var file := FileAccess.open("user://marginal-zero.json", FileAccess.WRITE)
	if file != null:
		file.store_string(JSON.stringify(data))

# ------------------------------------------------- vida na cidade (offline)
func _on_life_reward(amount: int, text: String) -> void:
	credits = maxi(0, credits + amount)
	if amount > 0:
		xp += 25
	_popup(text)
	_beep()
	_refresh_profile()
	_save()


func _build_walker() -> void:
	walker = _spawn_person(PEOPLE[character_index % PEOPLE.size()], Vector3(2.4, 0.14, 10), 0.0, "andar")
	walker.visible = false
	walker_player = walker.find_child("AnimationPlayer", true, false) as AnimationPlayer


func _update_walk(delta: float) -> void:
	if walker == null:
		return
	var turn := 0.0
	if touch.left or Input.is_action_pressed("mz_left"):
		turn += 1.0
	if touch.right or Input.is_action_pressed("mz_right"):
		turn -= 1.0
	walk_heading += turn * delta * 2.4
	var move := 0.0
	if touch.gas or Input.is_action_pressed("mz_gas"):
		move += 1.0
	if touch.brake or Input.is_action_pressed("mz_brake"):
		move -= 0.55
	var speed := 7.5 if touch.nitro else 4.2
	var dir := Vector3(sin(walk_heading), 0, cos(walk_heading))
	walker.global_position += dir * move * speed * delta
	walker.global_position.x = clampf(walker.global_position.x, -124.0, 124.0)
	walker.global_position.z = clampf(walker.global_position.z, -124.0, 124.0)
	for rect in buildings:
		var r: Rect2 = rect
		if r.grow(0.45).has_point(Vector2(walker.global_position.x, walker.global_position.z)):
			var c := r.get_center()
			var dx := walker.global_position.x - c.x
			var dz := walker.global_position.z - c.y
			if absf(dx) / maxf(r.size.x, 0.1) > absf(dz) / maxf(r.size.y, 0.1):
				walker.global_position.x = c.x + signf(dx if dx != 0.0 else 1.0) * (r.size.x * 0.5 + 0.45)
			else:
				walker.global_position.z = c.y + signf(dz if dz != 0.0 else 1.0) * (r.size.y * 0.5 + 0.45)
	walker.global_position.y = 0.14
	walker.rotation.y = walk_heading
	if walker_player != null and is_instance_valid(walker_player):
		walker_player.speed_scale = 1.6 if absf(move) > 0.05 else 0.25
	var cam_target := walker.global_position + Vector3(0, 1.6, 0)
	var cam_desired := walker.global_position - dir * 6.5 + Vector3(0, 3.0, 0)
	camera.global_position = camera.global_position.lerp(cam_desired, clampf(delta * 4.0, 0.0, 1.0))
	camera.look_at(cam_target, Vector3.UP)
	if walker.global_position.distance_to(car.global_position) < 3.4:
		objective_label.text = "PERTO DE CARRO/ZONA: USE O BOTAO DE ACAO (F)"
	if Input.is_action_just_pressed("mz_camera"):
		_set_state("drive")


func _photo_mode() -> void:
	lobby_ui.visible = false
	garage_ui.visible = false
	person_ui.visible = false
	hud.set_drive_visible(false)
	await get_tree().process_frame
	await get_tree().process_frame
	var path := life.capture_photo()
	_set_state(state)
	_popup("FOTO SALVA NO JOGO" if path != "" else "FOTO FALHOU")


func _car_entry(car_id: String) -> Dictionary:
	for entry in CAR_CATALOG:
		if String(entry["id"]) == car_id:
			return entry
	return CAR_CATALOG[0]


func _cycle_car() -> void:
	var ids: Array = []
	for entry in CAR_CATALOG:
		ids.append(String(entry["id"]))
	var next_id := String(ids[(ids.find(selected_car) + 1) % ids.size()])
	var entry := _car_entry(next_id)
	if not owned_cars.has(next_id):
		var price := int(entry["price"])
		if credits < price:
			_popup("%s: $%s (SEM CREDITOS)" % [String(entry["name"]), _money(price)])
			return
		credits -= price
		owned_cars.append(next_id)
		_popup("COMPROU %s" % String(entry["name"]))
	else:
		_popup("CARRO: %s" % String(entry["name"]))
	selected_car = next_id
	_apply_car_model(next_id)
	_refresh_profile()
	_refresh_garage()
	_save()


func _apply_car_model(car_id: String) -> void:
	var entry := _car_entry(car_id)
	var old := visual_root.get_node_or_null("CarModel")
	if old != null:
		visual_root.remove_child(old)
		old.queue_free()
	var scene := load(String(entry["path"])) as PackedScene
	if scene == null:
		return
	var model := scene.instantiate() as Node3D
	model.name = "CarModel"
	model.scale = Vector3.ONE * float(entry["scale"])
	model.position = Vector3(0, float(entry["y"]), 0)
	model.rotation.y = PI
	visual_root.add_child(model)
	visual_root.move_child(model, 0)
	_sync_car_addons(String(entry["path"]))
	if tuning != null:
		tuning.refresh_paint_materials()
