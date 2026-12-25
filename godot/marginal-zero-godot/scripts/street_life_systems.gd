class_name StreetLifeSystems
extends Node3D
## Marginal Zero (Godot, offline): missoes, policia/radar, dia-noite,
## chuva, modo foto, replay de drift e piloto andando na garagem.
## Sem online/servidor: tudo roda no aparelho e salva em JSON local.
##
## Arvore de nos: Node3D "StreetLifeSystems" filho da cena principal.
## O main chama setup() com carro, camera, sol, Environment e sky.

signal reward(amount: int, text: String)
signal popup(text: String)

const POLICE_PATH := "res://assets/kenney/car-kit/police.glb"
const MISSIONS: Array[Dictionary] = [
	{"name": "ENTREGA NA ORLA", "kind": "goto", "pos": Vector3(-72, 0, 24), "reward": 3500, "target": 0.0},
	{"name": "DRIFT TOTAL 400 PTS", "kind": "drift", "pos": Vector3(0, 0, -48), "reward": 4200, "target": 400.0},
	{"name": "RADAR: PASSE A 130 KM/H", "kind": "speed", "pos": Vector3(48, 0, 0), "reward": 3000, "target": 130.0},
	{"name": "ENCONTRO NO PIER", "kind": "goto", "pos": Vector3(-72, 0, -24), "reward": 3800, "target": 0.0},
	{"name": "DRIFT TOTAL 900 PTS", "kind": "drift", "pos": Vector3(72, 0, 72), "reward": 6500, "target": 900.0},
	{"name": "VOLTA AO CENTRO", "kind": "goto", "pos": Vector3(0, 0, 10), "reward": 5000, "target": 0.0},
	{"name": "HISTORIA 1: O ENCONTRO", "kind": "goto", "pos": Vector3(-72, 0, 24), "reward": 6000, "target": 0.0},
	{"name": "TAXI: PEGUE O PASSAGEIRO", "kind": "taxi", "pos": Vector3(8.6, 0, -20), "pos2": Vector3(-72, 0, 72), "reward": 5500, "target": 0.0},
	{"name": "ENTREGA EXPRESSA", "kind": "taxi", "pos": Vector3(36, 0, 32), "pos2": Vector3(72, 0, -72), "reward": 7000, "target": 0.0},
	{"name": "CORRIDA ILEGAL: 75s", "kind": "illegal", "pos": Vector3(72, 0, 72), "reward": 12000, "target": 75.0},
	{"name": "HISTORIA 2: FUGA DO CENTRO", "kind": "illegal", "pos": Vector3(-72, 0, -24), "reward": 14000, "target": 90.0},
	{"name": "TAXI NOTURNO", "kind": "taxi", "pos": Vector3(-10.5, 0, -8), "pos2": Vector3(48, 0, 96), "reward": 8000, "target": 0.0},
]
const RADARS: Array[Vector3] = [Vector3(0, 0, -48), Vector3(48, 0, 0), Vector3(-48, 0, 72), Vector3(72, 0, -24)]
const RADAR_LIMIT := 80.0

var _car: Node3D
var _camera: Camera3D
var _sun: DirectionalLight3D
var _env: Environment
var _sky_mat: ProceduralSkyMaterial

var mission_index := 0
var missions_done := 0
var _mission_progress := 0.0
var _mission_stage := 0
var _mission_timer := 0.0
var _foggy := false
var _marker: Node3D
var _marker_label: Label3D
var _elapsed := 0.0

var wanted := 0
var _wanted_decay := 0.0
var _radar_cooldown := 0.0
var _bust_timer := 0.0
var _police: Array[Dictionary] = []
var _siren_phase := 0.0

var hour := 18.7
var raining := false
var _weather_timer := 75.0
var _rain: GPUParticles3D
var _dry_grip := 1.35
var _rain_grip_applied := false
var _last_applied_hour := -99.0
var _garage_model: Node3D
var _garage_player: AnimationPlayer
var _rng := RandomNumberGenerator.new()

var _record_pos: Array[Vector3] = []
var _record_rot: Array[float] = []
var _record_timer := 0.0
var _replay_active := false
var _replay_index := 0.0
var _ghost: Node3D

var _walk_angle := 0.65


func setup(car_node: Node3D, camera_node: Camera3D, sun_node: DirectionalLight3D,
		env_res: Environment, sky_material: ProceduralSkyMaterial) -> void:
	_car = car_node
	_camera = camera_node
	_sun = sun_node
	_env = env_res
	_sky_mat = sky_material
	_rng.seed = 20261221
	_build_marker()
	_build_police()
	_build_rain()
	_build_ghost()
	_apply_time_of_day()


func _mat(color: Color, emission := 0.0, alpha := 1.0) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	var c := color
	c.a = alpha
	m.albedo_color = c
	m.roughness = 0.35
	m.metallic = 0.25
	if alpha < 1.0:
		m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	if emission > 0.0:
		m.emission_enabled = true
		m.emission = color
		m.emission_energy_multiplier = emission
	return m


func _box(parent: Node, pos: Vector3, size: Vector3, mat: Material) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh.material = mat
	mi.mesh = mesh
	mi.position = pos
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	parent.add_child(mi)
	return mi


# ------------------------------------------------------------------ missoes
func _build_marker() -> void:
	_marker = Node3D.new()
	add_child(_marker)
	var beam := MeshInstance3D.new()
	var cyl := CylinderMesh.new()
	cyl.top_radius = 2.6
	cyl.bottom_radius = 2.6
	cyl.height = 26.0
	cyl.material = _mat(Color(1.0, 0.62, 0.08), 1.6, 0.28)
	beam.mesh = cyl
	beam.position = Vector3(0, 13, 0)
	beam.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_marker.add_child(beam)
	_marker_label = Label3D.new()
	_marker_label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	_marker_label.font_size = 128
	_marker_label.modulate = Color(1, 0.82, 0.3)
	_marker_label.outline_size = 18
	_marker_label.position = Vector3(0, 7.5, 0)
	_marker.add_child(_marker_label)
	_refresh_marker()


func _mission() -> Dictionary:
	return MISSIONS[mission_index % MISSIONS.size()]


func _refresh_marker() -> void:
	if _marker == null:
		return
	var m := _mission()
	_marker.position = m["pos2"] if (_mission_stage == 1 and m.has("pos2")) else m["pos"]
	_marker_label.text = "MISSAO\n" + String(m["name"]) + ("\nLEVE AO DESTINO" if _mission_stage == 1 else "")


func objective_text() -> String:
	var m := _mission()
	var clock := "%02d:%02d" % [int(hour), int(fmod(hour, 1.0) * 60.0)]
	var wanted_text := ""
	if wanted > 0:
		wanted_text = "  " + "*".repeat(wanted)
	var weather := "CHUVA" if raining else "SECO"
	var progress := ""
	if String(m["kind"]) == "illegal":
		progress = " %ds" % int(maxf(float(m["target"]) - _mission_timer, 0.0))
	elif String(m["kind"]) == "taxi":
		progress = " PASSAGEIRO A BORDO" if _mission_stage == 1 else " PEGUE NO MARCADOR"
	elif String(m["kind"]) != "goto":
		progress = " %d/%d" % [int(_mission_progress), int(float(m["target"]))]
	return "%s %s%s\nMISSAO: %s%s  +$%d" % [clock, weather, wanted_text, String(m["name"]), progress, int(m["reward"])]


func _complete_mission() -> void:
	var m := _mission()
	missions_done += 1
	mission_index += 1
	_mission_progress = 0.0
	_mission_stage = 0
	_mission_timer = 0.0
	reward.emit(int(m["reward"]), "MISSAO COMPLETA +$%d" % int(m["reward"]))
	_refresh_marker()


func _update_mission(delta: float, speed_kmh: float, drifting: bool, slip_deg: float) -> void:
	var m := _mission()
	match String(m["kind"]):
		"goto":
			if _car.global_position.distance_to(m["pos"]) < 7.0:
				_complete_mission()
		"drift":
			if drifting:
				_mission_progress += absf(slip_deg) * speed_kmh * 0.02 * delta
			if _mission_progress >= float(m["target"]):
				_complete_mission()
		"speed":
			_mission_progress = maxf(_mission_progress, speed_kmh)
			if speed_kmh >= float(m["target"]):
				_complete_mission()
		"taxi":
			var dest: Vector3 = m["pos2"] if _mission_stage == 1 else m["pos"]
			if _car.global_position.distance_to(dest) < 7.5:
				if _mission_stage == 0:
					_mission_stage = 1
					popup.emit("PASSAGEIRO A BORDO: SIGA O MARCADOR")
					_refresh_marker()
				else:
					_complete_mission()
		"illegal":
			_mission_timer += delta
			if _car.global_position.distance_to(m["pos"]) < 8.0:
				add_wanted(1, "CORRIDA ILEGAL")
				_complete_mission()
			elif _mission_timer > float(m["target"]):
				_mission_timer = 0.0
				popup.emit("TEMPO ESGOTADO: TENTE DE NOVO")


# ------------------------------------------------------------------ policia
func _build_police() -> void:
	for i in range(4):
		var root := Node3D.new()
		root.visible = false
		add_child(root)
		if ResourceLoader.exists(POLICE_PATH):
			var scene := load(POLICE_PATH) as PackedScene
			if scene != null:
				var model := scene.instantiate() as Node3D
				model.scale = Vector3.ONE * 1.55
				model.rotation.y = PI
				root.add_child(model)
		if root.get_child_count() == 0:
			_box(root, Vector3(0, 0.5, 0), Vector3(1.85, 0.6, 4.4), _mat(Color(0.92, 0.94, 0.97)))
			_box(root, Vector3(0, 0.92, 0.15), Vector3(1.6, 0.5, 2.0), _mat(Color(0.05, 0.08, 0.16)))
		_box(root, Vector3(0, 0.62, -2.42), Vector3(1.35, 0.17, 0.06), _mat(Color(1, 0.94, 0.76), 2.6))
		_box(root, Vector3(0, 0.66, 2.42), Vector3(1.35, 0.17, 0.06), _mat(Color(1, 0.08, 0.12), 2.6))
		_box(root, Vector3(-0.42, 1.32, 0), Vector3(0.72, 0.2, 0.5), _mat(Color(1, 0.08, 0.12), 3.0))
		_box(root, Vector3(0.42, 1.32, 0), Vector3(0.72, 0.2, 0.5), _mat(Color(0.1, 0.35, 1), 3.0))
		var siren := OmniLight3D.new()
		siren.position = Vector3(0, 1.8, 0)
		siren.omni_range = 16.0
		siren.light_energy = 2.2
		root.add_child(siren)
		_police.append({"node": root, "siren": siren, "vel": Vector3.ZERO})


func add_wanted(amount: int, reason: String) -> void:
	var before := wanted
	wanted = clampi(wanted + amount, 0, 5)
	_wanted_decay = 0.0
	if wanted > before:
		popup.emit("POLICIA: %s  NIVEL %d" % [reason, wanted])
		_spawn_police()


func _spawn_police() -> void:
	var active_count := mini(1 + wanted, _police.size())
	for i in _police.size():
		if i >= active_count:
			(_police[i]["node"] as Node3D).visible = false
			continue
		var entry := _police[i]
		var node := entry["node"] as Node3D
		if not node.visible:
			var angle := _rng.randf_range(0.0, TAU)
			node.global_position = _car.global_position + Vector3(sin(angle), 0, cos(angle)) * 55.0
			node.visible = true
			entry["vel"] = Vector3.ZERO


func _update_police(delta: float, speed_kmh: float) -> void:
	_siren_phase += delta * 7.0
	if wanted <= 0:
		for entry in _police:
			(entry["node"] as Node3D).visible = false
		_bust_timer = 0.0
		return
	_spawn_police()
	var nearest := 999.0
	for i in _police.size():
		var entry := _police[i]
		var node := entry["node"] as Node3D
		if not node.visible:
			continue # viatura fora do nivel atual nao persegue invisivel
		var siren := entry["siren"] as OmniLight3D
		siren.light_color = Color(1, 0.1, 0.15) if sin(_siren_phase + float(i) * PI) > 0.0 else Color(0.15, 0.4, 1)
		var to_player := _car.global_position - node.global_position
		to_player.y = 0.0
		var dist := to_player.length()
		nearest = minf(nearest, dist)
		var max_speed := 15.0 + float(wanted) * 3.2
		var desired := Vector3.ZERO
		if dist > 4.5:
			desired = to_player.normalized() * max_speed
		var vel := entry["vel"] as Vector3
		vel = vel.lerp(desired, clampf(delta * 1.4, 0.0, 1.0))
		entry["vel"] = vel
		node.global_position += vel * delta
		node.global_position.y = 0.0
		node.global_position.x = clampf(node.global_position.x, -124.0, 124.0)
		node.global_position.z = clampf(node.global_position.z, -124.0, 124.0)
		if vel.length() > 0.6:
			node.rotation.y = lerp_angle(node.rotation.y, atan2(vel.x, vel.z) + PI, clampf(delta * 4.0, 0.0, 1.0))
	if nearest < 7.0 and speed_kmh < 16.0:
		_bust_timer += delta
		if _bust_timer > 3.0:
			var fine := 1200 * wanted
			wanted = 0
			_bust_timer = 0.0
			reward.emit(-fine, "PEGO PELA POLICIA -$%d" % fine)
	else:
		_bust_timer = maxf(0.0, _bust_timer - delta)
	_wanted_decay += delta
	if _wanted_decay > 28.0 and nearest > 42.0:
		wanted = maxi(0, wanted - 1)
		_wanted_decay = 0.0
		popup.emit("POLICIA PERDEU VOCE" if wanted == 0 else "PROCURA BAIXOU: NIVEL %d" % wanted)


func _update_radar(speed_kmh: float) -> void:
	if _radar_cooldown > 0.0 or speed_kmh < RADAR_LIMIT + 25.0:
		return
	for radar in RADARS:
		if _car.global_position.distance_to(radar) < 9.0:
			_radar_cooldown = 18.0
			add_wanted(1, "RADAR %d KM/H" % int(speed_kmh))
			return


# -------------------------------------------------------------- clima/tempo
func _build_rain() -> void:
	_rain = GPUParticles3D.new()
	_rain.amount = 1100
	_rain.lifetime = 0.85
	_rain.preprocess = 0.85
	_rain.emitting = false
	var process := ParticleProcessMaterial.new()
	process.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX
	process.emission_box_extents = Vector3(26, 1, 26)
	process.direction = Vector3(0.12, -1, 0)
	process.spread = 4.0
	process.initial_velocity_min = 17.0
	process.initial_velocity_max = 22.0
	process.gravity = Vector3.ZERO
	_rain.process_material = process
	var drop := BoxMesh.new()
	drop.size = Vector3(0.018, 0.42, 0.018)
	drop.material = _mat(Color(0.72, 0.86, 1), 0.35, 0.55)
	_rain.draw_pass_1 = drop
	_rain.visibility_aabb = AABB(Vector3(-32, -22, -32), Vector3(64, 44, 64))
	add_child(_rain)


func toggle_rain() -> bool:
	raining = not raining
	_weather_timer = 90.0
	_rain.emitting = raining
	_apply_time_of_day(true) # neblina da chuva entra na hora
	return raining


func _apply_time_of_day(force := false) -> void:
	if _sun == null or _sky_mat == null or _env == null:
		return
	# So reaplica quando a hora anda de verdade: mexer no ProceduralSky
	# todo frame forca redesenho do ceu/reflexo sem ganho visual.
	if not force and absf(hour - _last_applied_hour) < 0.01:
		return
	_last_applied_hour = hour
	var day := clampf(sin((hour - 6.0) / 12.0 * PI), 0.0, 1.0)
	var dusk := clampf(1.0 - absf(hour - 18.7) / 2.4, 0.0, 1.0)
	_sun.rotation_degrees = Vector3(-lerpf(8.0, 62.0, day), -48.0 + hour * 4.0, 0)
	_sun.light_energy = lerpf(0.62, 1.65, day) # luar forte: noite nunca preta
	_sun.light_color = Color(0.62, 0.74, 1.0).lerp(Color(1.0, 0.94, 0.84), day).lerp(Color(1.0, 0.55, 0.3), dusk * 0.75)
	_sky_mat.sky_top_color = Color(0.05, 0.09, 0.26).lerp(Color(0.16, 0.42, 0.85), day)
	# Brilho da cidade no horizonte a noite; laranja no por do sol.
	_sky_mat.sky_horizon_color = Color(0.16, 0.2, 0.42).lerp(Color(0.72, 0.82, 0.95), day).lerp(Color(1.0, 0.45, 0.2), dusk)
	_sky_mat.ground_horizon_color = Color(0.1, 0.1, 0.2).lerp(Color(0.45, 0.42, 0.38), day).lerp(Color(0.42, 0.2, 0.14), dusk)
	_env.ambient_light_color = Color(0.42, 0.52, 0.78).lerp(Color(1, 1, 1), day)
	_env.ambient_light_energy = lerpf(0.95, 0.95, day)
	_env.tonemap_exposure = lerpf(1.32, 1.08, day)
	_env.adjustment_brightness = lerpf(1.14, 1.05, day)
	_env.adjustment_contrast = lerpf(1.0, 1.1, day)
	_env.fog_light_color = Color(0.12, 0.16, 0.32).lerp(Color(0.62, 0.72, 0.85), day).lerp(Color(0.62, 0.36, 0.28), dusk)
	_env.fog_density = 0.0032 if raining else (0.0045 if _foggy else 0.0016)


func _update_weather(delta: float) -> void:
	hour = fmod(hour + delta / 90.0, 24.0)
	_weather_timer -= delta
	if _weather_timer <= 0.0:
		_weather_timer = _rng.randf_range(70.0, 130.0)
		raining = _rng.randf() < 0.32
		_foggy = not raining and _rng.randf() < 0.3
		_rain.emitting = raining
		popup.emit("CHUVA NA CIDADE" if raining else ("NEBLINA NA CIDADE" if _foggy else "CEU LIMPO"))
		_apply_time_of_day(true)
	_apply_time_of_day()
	if _rain != null and _car != null:
		_rain.global_position = _car.global_position + Vector3(0, 19, 0)
	# Chuva reduz a aderencia uma vez; ao secar, restaura o grip do tuning.
	# (Antes o valor reduzido virava o novo "seco" e cada chuva baixava
	# mais 18% para sempre.)
	if _car != null:
		if raining and not _rain_grip_applied:
			_dry_grip = float(_car.get("tire_grip"))
			_car.set("tire_grip", _dry_grip * 0.82)
			_rain_grip_applied = true
		elif not raining and _rain_grip_applied:
			# Se o tuning mudou o grip durante a chuva, respeita o novo.
			if absf(float(_car.get("tire_grip")) - _dry_grip * 0.82) < 0.01:
				_car.set("tire_grip", _dry_grip)
			_rain_grip_applied = false


# ------------------------------------------------------------- foto/replay
func _build_ghost() -> void:
	_ghost = Node3D.new()
	_ghost.visible = false
	add_child(_ghost)
	var ghost_mat := _mat(Color(0.25, 0.9, 1), 1.2, 0.5)
	_box(_ghost, Vector3(0, 0.5, 0), Vector3(1.85, 0.55, 4.4), ghost_mat)
	_box(_ghost, Vector3(0, 0.9, 0.15), Vector3(1.58, 0.5, 2.0), ghost_mat)
	_box(_ghost, Vector3(0, 1.05, 2.05), Vector3(1.8, 0.12, 0.45), ghost_mat)


func toggle_replay() -> bool:
	if _record_pos.size() < 20:
		return false
	_replay_active = not _replay_active
	_replay_index = 0.0
	_ghost.visible = _replay_active
	return _replay_active


func _update_replay(delta: float, driving: bool) -> void:
	if driving and _car != null:
		_record_timer -= delta
		if _record_timer <= 0.0:
			_record_timer = 0.1
			_record_pos.append(_car.global_position)
			_record_rot.append(_car.global_rotation.y)
			if _record_pos.size() > 600:
				_record_pos.pop_front()
				_record_rot.pop_front()
	if _replay_active and _record_pos.size() > 1:
		_replay_index += delta * 10.0
		if _replay_index >= float(_record_pos.size() - 1):
			_replay_index = 0.0
		var i := int(_replay_index)
		var frac := _replay_index - float(i)
		_ghost.global_position = _record_pos[i].lerp(_record_pos[i + 1], frac)
		_ghost.rotation.y = lerp_angle(_record_rot[i], _record_rot[i + 1], frac)


func capture_photo() -> String:
	var image := get_viewport().get_texture().get_image()
	var path := "user://foto-marginal-zero.png"
	if image != null and image.save_png(path) == OK:
		return path
	return ""


# ---------------------------------------------------------- piloto garagem
func update_garage_walk(person_anchor: Node3D, delta: float) -> void:
	if person_anchor == null:
		return
	var model := person_anchor.get_node_or_null("PilotoModelo") as Node3D
	if model == null:
		return
	# Vitrine: gira devagar no palco, junto do chapeu/oculos/letreiro.
	# (Orbitar o carro deixava a roupa flutuando no palco vazio.)
	_walk_angle += delta * 0.45
	model.rotation.y = -0.65 + sin(_walk_angle) * 0.55
	if _garage_model != model:
		_garage_model = model
		_garage_player = model.find_child("AnimationPlayer", true, false) as AnimationPlayer
	if _garage_player != null and is_instance_valid(_garage_player) \
			and not _garage_player.current_animation.to_lower().contains("parado"):
		for n in _garage_player.get_animation_list():
			if String(n).to_lower().contains("parado"):
				_garage_player.get_animation(n).loop_mode = Animation.LOOP_LINEAR
				_garage_player.play(n)
				break


# ------------------------------------------------------------------- update
func update_life(delta: float, driving: bool) -> void:
	if _car == null:
		return
	_elapsed += delta
	_radar_cooldown = maxf(0.0, _radar_cooldown - delta)
	_update_weather(delta)
	_update_replay(delta, driving)
	if _marker != null:
		_marker.visible = driving
		var pulse := 1.0 + sin(_elapsed * 3.2) * 0.12
		_marker.scale = Vector3(pulse, 1, pulse)
	if not driving:
		return
	var speed_kmh := float(_car.get("speed_kmh"))
	var drifting := bool(_car.get("is_drifting"))
	var slip := float(_car.get("slip_angle_deg"))
	_update_mission(delta, speed_kmh, drifting, slip)
	_update_radar(speed_kmh)
	_update_police(delta, speed_kmh)
