extends Node3D
## Marginal Zero - Godot. Cidade original inspirada em Los Angeles:
## centro, palmeiras, orla/pier, colinas, drift, corrida e HUD touch. Sem paywall.

class MiniMap:
	extends Control
	var car_pos := Vector2.ZERO
	var heading := 0.0
	var checkpoint := Vector2(48, -48)
	var traffic: Array = []
	func _draw() -> void:
		var c := size * 0.5
		var r := minf(size.x, size.y) * 0.48
		draw_circle(c, r, Color(0.02, 0.05, 0.1, 0.82))
		draw_arc(c, r, 0, TAU, 64, Color(0.35, 0.8, 1, 0.9), 3.0)
		var scale := r / 110.0
		for i in range(-4, 5):
			var o := float(i) * 24.0
			var a := c + Vector2((o - car_pos.x) * scale, (car_pos.y + 110.0) * scale)
			var b := c + Vector2((o - car_pos.x) * scale, (car_pos.y - 110.0) * scale)
			draw_line(a, b, Color(0.55, 0.65, 0.8, 0.55), 3.0)
			var d := c + Vector2((-110.0 - car_pos.x) * scale, (o - car_pos.y) * scale)
			var e := c + Vector2((110.0 - car_pos.x) * scale, (o - car_pos.y) * scale)
			draw_line(d, e, Color(0.55, 0.65, 0.8, 0.55), 3.0)
		var cp := c + Vector2(checkpoint.x - car_pos.x, checkpoint.y - car_pos.y) * scale
		if cp.distance_to(c) < r - 8.0:
			draw_circle(cp, 7.0, Color(1, 0.55, 0.1))
		for t in traffic:
			var p: Vector2 = t
			var tp := c + Vector2(p.x - car_pos.x, p.y - car_pos.y) * scale
			if tp.distance_to(c) < r - 5.0:
				draw_circle(tp, 3.5, Color(1, 0.85, 0.3))
		var fwd := Vector2(-sin(heading), -cos(heading))
		var right := Vector2(-fwd.y, fwd.x)
		draw_colored_polygon(PackedVector2Array([c + fwd * 16.0, c - fwd * 10.0 + right * 9.0, c - fwd * 10.0 - right * 9.0]), Color(0.2, 0.85, 1))
		draw_string(get_theme_default_font(), c + Vector2(-6, -r + 20), "N", HORIZONTAL_ALIGNMENT_LEFT, -1, 20, Color.WHITE)

class Tach:
	extends Control
	var kmh := 0.0
	var rpm := 0.0
	var gear := 1
	func _draw() -> void:
		var c := size * 0.5
		var r := minf(size.x, size.y) * 0.47
		draw_circle(c, r, Color(0.01, 0.03, 0.07, 0.88))
		draw_arc(c, r, 0, TAU, 72, Color(0.75, 0.9, 1, 0.95), 4.0)
		for i in range(0, 13):
			var a := deg_to_rad(135.0 + float(i) * 22.5)
			var col := Color(1, 0.25, 0.2) if i >= 10 else Color(0.8, 0.92, 1)
			draw_line(c + Vector2(cos(a), sin(a)) * (r - 18.0), c + Vector2(cos(a), sin(a)) * (r - 5.0), col, 3.0)
			var p := c + Vector2(cos(a), sin(a)) * (r - 38.0) + Vector2(-14, 6)
			draw_string(get_theme_default_font(), p, str(i * 20), HORIZONTAL_ALIGNMENT_LEFT, -1, 17, col)
		var frac := clampf(kmh / 240.0, 0.0, 1.0)
		var na := deg_to_rad(135.0 + frac * 270.0)
		draw_line(c, c + Vector2(cos(na), sin(na)) * (r - 24.0), Color(1, 0.45, 0.15), 5.0)
		draw_circle(c, 10.0, Color(0.1, 0.2, 0.35))
		var font := get_theme_default_font()
		draw_string(font, c + Vector2(-42, 58), str(int(round(kmh))), HORIZONTAL_ALIGNMENT_LEFT, -1, 54, Color.WHITE)
		draw_string(font, c + Vector2(-28, 84), "km/h", HORIZONTAL_ALIGNMENT_LEFT, -1, 20, Color(0.75, 0.9, 1))
		draw_string(font, c + Vector2(-52, 112), "RPM %.1f  MARCHA %d" % [rpm, gear], HORIZONTAL_ALIGNMENT_LEFT, -1, 18, Color(0.9, 0.95, 1))

var car: Node3D
var camera: Camera3D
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
var drive_ui: Control
var profile_label: Label
var objective_label: Label
var popup_label: Label
var drift_label: Label
var race_label: Label
var garage_label: Label
var minimap: MiniMap
var tach: Tach
var checkpoint_node: Node3D
var engine_player: AudioStreamPlayer
var drift_player: AudioStreamPlayer
var beep_player: AudioStreamPlayer
var mat_cache := {}
var facade_mats: Array = []
var asphalt_mat: StandardMaterial3D
var sidewalk_mat: StandardMaterial3D

const CITY_LIMIT := 104.0
const CHECKPOINTS := [Vector3(48, 0, -48), Vector3(48, 0, 48), Vector3(-48, 0, 48), Vector3(-48, 0, -48), Vector3(0, 0, -72)]
const PEOPLE := [
	"res://assets/pessoa-rally_driver_man_01.glb",
	"res://assets/pessoa-rally_driver_woman_01.glb",
	"res://assets/pessoa-crowd_mechanic_man_navy_overalls.glb",
	"res://assets/pessoa-crowd_spectator_woman_pink_tshirt.glb",
	"res://assets/pessoa-crowd_spectator_man_red_shirt_cap.glb",
]
const PAINTS := [Color(0.1, 0.85, 1), Color(1, 0.2, 0.75), Color(1, 0.55, 0.1), Color(0.45, 1, 0.35), Color(0.65, 0.35, 1)]

func _ready() -> void:
	_load_save()
	_make_materials()
	_build_environment()
	_build_city()
	_build_car()
	_build_people()
	_build_traffic()
	_build_checkpoint()
	_build_audio()
	_build_ui()
	_set_state("lobby")
	_popup("MARGINAL ZERO")

func _process(delta: float) -> void:
	elapsed += delta
	_update_people(delta)
	_update_traffic(delta)
	if state == "drive":
		_update_drive(delta)
	else:
		_update_showcase_camera(delta)
	if popup_label != null and popup_label.modulate.a > 0.0:
		popup_label.modulate.a = maxf(0.0, popup_label.modulate.a - delta * 0.45)

# ------------------------------------------------------------------ gameplay
func _update_drive(delta: float) -> void:
	var steer_target := 0.0
	if touch.left or Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT):
		steer_target += 1.0
	if touch.right or Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT):
		steer_target -= 1.0
	var steer_rate := 4.2 if steer_target != 0.0 else 6.0
	steer_current = move_toward(steer_current, steer_target, steer_rate * delta)
	gas_value = move_toward(gas_value, 1.0 if (touch.gas or Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP)) else 0.0, 5.0 * delta)
	brake_value = move_toward(brake_value, 1.0 if (touch.brake or Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN)) else 0.0, 6.0 * delta)
	var handbrake: bool = touch.drift or Input.is_key_pressed(KEY_SPACE)
	var boosting: bool = (touch.nitro or Input.is_key_pressed(KEY_SHIFT)) and nitro > 1.0 and gas_value > 0.2
	if boosting:
		nitro = maxf(0.0, nitro - delta * (16.0 - float(nitro_level) * 1.5))
	else:
		nitro = minf(100.0, nitro + delta * 2.2)

	var forward := Vector3(-sin(heading), 0, -cos(heading))
	var right := Vector3(cos(heading), 0, -sin(heading))
	var fwd_speed := velocity.dot(forward)
	var lat_speed := velocity.dot(right)
	var max_speed := 46.0 + float(engine_level) * 3.0 + (10.0 if boosting else 0.0)
	var accel := 25.0 + float(engine_level) * 2.4
	if gas_value > 0.0:
		var curve := clampf(1.0 - maxf(fwd_speed, 0.0) / (max_speed * 1.25), 0.22, 1.0)
		fwd_speed += accel * curve * gas_value * delta
		if boosting:
			fwd_speed += 17.0 * delta
	if brake_value > 0.0:
		if fwd_speed > 0.6:
			fwd_speed -= 40.0 * brake_value * delta
		else:
			fwd_speed -= 15.0 * brake_value * delta
	if gas_value == 0.0 and brake_value == 0.0:
		fwd_speed = move_toward(fwd_speed, 0.0, 6.5 * delta)
	fwd_speed -= fwd_speed * 0.16 * delta
	fwd_speed = clampf(fwd_speed, -11.0, max_speed)

	# Direcao de bicicleta: angulo menor em alta, contraesterco no drift.
	var speed_ratio := clampf(absf(fwd_speed) / max_speed, 0.0, 1.0)
	var max_angle := lerpf(0.58, 0.27, speed_ratio)
	if handbrake:
		max_angle = 0.72
	var yaw := steer_current * max_angle * fwd_speed / 2.75
	heading += clampf(yaw, -1.85, 1.85) * delta
	forward = Vector3(-sin(heading), 0, -cos(heading))
	right = Vector3(cos(heading), 0, -sin(heading))
	fwd_speed = velocity.dot(forward) if absf(fwd_speed) < 0.01 else fwd_speed
	lat_speed = velocity.dot(right)
	var grip := (2.0 + float(tire_level) * 0.25) if handbrake else (9.5 + float(tire_level) * 0.8)
	lat_speed = move_toward(lat_speed, 0.0, grip * (absf(lat_speed) * 0.75 + 1.0) * delta)
	if handbrake and absf(fwd_speed) > 7.0:
		lat_speed += -steer_current * 7.5 * delta
		fwd_speed = move_toward(fwd_speed, fwd_speed * 0.82, 5.0 * delta)
	velocity = forward * fwd_speed + right * lat_speed
	car.global_position += velocity * delta
	car.global_position.y = 0.0
	car.global_position.x = clampf(car.global_position.x, -CITY_LIMIT, CITY_LIMIT)
	car.global_position.z = clampf(car.global_position.z, -CITY_LIMIT, CITY_LIMIT)
	car.rotation.y = heading
	car.rotation.z = lerpf(car.rotation.z, clampf(-lat_speed * 0.012 - steer_current * speed_ratio * 0.035, -0.09, 0.09), clampf(delta * 7.0, 0.0, 1.0))
	car.rotation.x = lerpf(car.rotation.x, clampf(-gas_value * 0.018 + brake_value * 0.028, -0.03, 0.045), clampf(delta * 6.0, 0.0, 1.0))
	_resolve_collisions()
	_update_traffic_collision(delta)

	for spinner in wheel_spinners:
		spinner.rotation.x += fwd_speed * delta / 0.34
	for pivot in front_pivots:
		pivot.rotation.y = steer_current * 0.48
	for m in tail_mats:
		m.emission_energy_multiplier = 4.5 if brake_value > 0.1 else 2.2

	# Camera suave, sem enjoar: segue o rumo com atraso curto e olha a frente.
	cam_heading = lerp_angle(cam_heading, heading, clampf(delta * 3.4, 0.0, 1.0))
	var cam_forward := Vector3(-sin(cam_heading), 0, -cos(cam_heading))
	var dist := 8.6 + speed_ratio * 2.4
	var desired := car.global_position - cam_forward * dist + Vector3.UP * (3.4 + speed_ratio * 0.7)
	camera.global_position = camera.global_position.lerp(desired, clampf(delta * 6.5, 0.0, 1.0))
	camera.look_at(car.global_position + forward * 8.0 + Vector3.UP * 1.15, Vector3.UP)
	camera.fov = lerpf(camera.fov, 68.0 + speed_ratio * 7.0 + (7.0 if boosting else 0.0), delta * 3.0)

	var kmh := absf(fwd_speed) * 3.6
	var gear := clampi(int(kmh / 42.0) + 1, 1, 6)
	tach.kmh = kmh
	tach.gear = gear
	tach.rpm = 0.9 + fmod(kmh, 42.0) / 42.0 * 5.6 + gas_value * 0.7
	tach.queue_redraw()
	minimap.car_pos = Vector2(car.global_position.x, car.global_position.z)
	minimap.heading = heading
	var cp: Vector3 = CHECKPOINTS[checkpoint_index]
	minimap.checkpoint = Vector2(cp.x, cp.z)
	minimap.traffic.clear()
	for t in traffic:
		minimap.traffic.append(Vector2(t.node.global_position.x, t.node.global_position.z))
	minimap.queue_redraw()

	var drift_angle := 0.0
	if velocity.length() > 5.0:
		drift_angle = rad_to_deg(forward.angle_to(velocity.normalized()))
	if drift_angle > 13.0 and absf(fwd_speed) > 8.0:
		drift_grace = 2.2
		drift_combo = minf(5.0, drift_combo + delta * 0.35)
		var gained := drift_angle * absf(fwd_speed) * 0.11 * drift_combo * delta
		drift_score += gained
		nitro = minf(100.0, nitro + delta * 5.0)
		drift_label.text = "DRIFT %d\nx%.1f MULTIPLICADOR" % [int(drift_score), drift_combo]
	else:
		drift_grace -= delta
		if drift_grace <= 0.0 and drift_score > 50.0:
			var reward := int(drift_score)
			credits += reward
			objective_done = mini(3, objective_done + 1)
			_popup("DRIFT +$%d" % reward)
			drift_score = 0.0
			drift_combo = 1.0
			drift_label.text = ""
			_refresh_profile()
		elif drift_score <= 50.0:
			drift_label.text = ""
	if engine_player != null:
		engine_player.pitch_scale = 0.65 + tach.rpm * 0.16
		engine_player.volume_db = -17.0 + gas_value * 6.0
	if drift_player != null:
		drift_player.volume_db = -26.0 + clampf(drift_angle / 45.0, 0.0, 1.0) * 15.0
	_update_checkpoint(delta)
	near_miss_cooldown = maxf(0.0, near_miss_cooldown - delta)

func _resolve_collisions() -> void:
	var p := Vector2(car.global_position.x, car.global_position.z)
	for rect in buildings:
		var grown: Rect2 = rect.grow(1.05)
		if grown.has_point(p):
			var options := [
				[absf(p.x - grown.position.x), Vector2(grown.position.x, p.y), Vector2(-1, 0)],
				[absf(p.x - grown.end.x), Vector2(grown.end.x, p.y), Vector2(1, 0)],
				[absf(p.y - grown.position.y), Vector2(p.x, grown.position.y), Vector2(0, -1)],
				[absf(p.y - grown.end.y), Vector2(p.x, grown.end.y), Vector2(0, 1)],
			]
			options.sort_custom(func(a, b): return a[0] < b[0])
			var out: Vector2 = options[0][1]
			var normal2: Vector2 = options[0][2]
			car.global_position.x = out.x
			car.global_position.z = out.y
			var normal := Vector3(normal2.x, 0, normal2.y)
			var into := velocity.dot(normal)
			if into < 0.0:
				velocity -= normal * into * 1.25
			velocity *= 0.82
			p = Vector2(car.global_position.x, car.global_position.z)

func _update_traffic_collision(delta: float) -> void:
	for t in traffic:
		var other: Node3D = t.node
		var diff := car.global_position - other.global_position
		diff.y = 0.0
		var dist := diff.length()
		if dist < 3.4 and dist > 0.01:
			car.global_position += diff.normalized() * (3.4 - dist)
			velocity *= 0.55
			_popup("BATIDA!")
		elif dist < 5.2 and velocity.length() > 16.0 and near_miss_cooldown <= 0.0:
			near_miss_cooldown = 2.5
			credits += 150
			drift_combo = minf(5.0, drift_combo + 0.5)
			_popup("QUASE! +$150")
			_refresh_profile()

func _update_checkpoint(delta: float) -> void:
	var cp: Vector3 = CHECKPOINTS[checkpoint_index]
	checkpoint_node.global_position = cp + Vector3.UP * 2.4
	checkpoint_node.rotation.y += delta * 1.4
	if race_mode:
		race_time += delta
		race_label.text = "CORRIDA  CP %d/5  %.1fs" % [checkpoint_index + 1, race_time]
	if car.global_position.distance_to(cp) < 6.0:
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
		checkpoint_index += 1
		if checkpoint_index >= CHECKPOINTS.size():
			checkpoint_index = 0
			if race_mode:
				credits += 5000
				_popup("CORRIDA COMPLETA %.1fs +$5000" % race_time)
				race_time = 0.0
		_refresh_profile()
	objective_label.text = "18:42  POR DO SOL\nDRIFT NA CURVA  %d / 3" % objective_done

func _update_showcase_camera(delta: float) -> void:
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
	var bases := [Color(0.34, 0.36, 0.42), Color(0.48, 0.38, 0.32), Color(0.25, 0.34, 0.46), Color(0.52, 0.47, 0.4), Color(0.3, 0.3, 0.34)]
	for i in bases.size():
		var m := StandardMaterial3D.new()
		m.albedo_texture = _facade_texture(bases[i], 1000 + i * 77)
		m.roughness = 0.72
		m.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
		facade_mats.append(m)
	asphalt_mat = StandardMaterial3D.new()
	var color_tex := load("res://assets/asfalto-Color.jpg") as Texture2D
	var normal_tex := load("res://assets/asfalto-NormalGL.jpg") as Texture2D
	var rough_tex := load("res://assets/asfalto-Roughness.jpg") as Texture2D
	if color_tex != null:
		asphalt_mat.albedo_texture = color_tex
		asphalt_mat.albedo_color = Color(0.42, 0.45, 0.52)
	else:
		asphalt_mat.albedo_color = Color(0.05, 0.055, 0.07)
	if normal_tex != null:
		asphalt_mat.normal_enabled = true
		asphalt_mat.normal_texture = normal_tex
		asphalt_mat.normal_scale = 0.7
	if rough_tex != null:
		asphalt_mat.roughness_texture = rough_tex
	asphalt_mat.roughness = 0.24
	asphalt_mat.metallic = 0.32
	asphalt_mat.metallic_specular = 0.85
	asphalt_mat.uv1_scale = Vector3(18, 18, 18)
	asphalt_mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	sidewalk_mat = StandardMaterial3D.new()
	sidewalk_mat.albedo_color = Color(0.24, 0.25, 0.28)
	sidewalk_mat.roughness = 0.38
	sidewalk_mat.metallic = 0.18

func _box(parent: Node, pos: Vector3, size: Vector3, mat: Material) -> MeshInstance3D:
	var mesh := BoxMesh.new()
	mesh.size = size
	var inst := MeshInstance3D.new()
	inst.mesh = mesh
	inst.position = pos
	inst.material_override = mat
	inst.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if maxf(size.x, maxf(size.y, size.z)) > 2.2 else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	inst.visibility_range_end = 240.0
	parent.add_child(inst)
	return inst

func _cyl(parent: Node, pos: Vector3, radius: float, height: float, mat: Material) -> MeshInstance3D:
	var mesh := CylinderMesh.new()
	mesh.top_radius = radius
	mesh.bottom_radius = radius
	mesh.height = height
	mesh.radial_segments = 14
	var inst := MeshInstance3D.new()
	inst.mesh = mesh
	inst.position = pos
	inst.material_override = mat
	inst.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if height > 2.4 else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	inst.visibility_range_end = 220.0
	parent.add_child(inst)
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
	parent.add_child(inst)
	return inst

func _sign(parent: Node, text: String, pos: Vector3, color: Color, size := 96, rot_y := 0.0) -> void:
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
	parent.add_child(label)

func _build_environment() -> void:
	var world_env := WorldEnvironment.new()
	var env := Environment.new()
	var sky := Sky.new()
	var sky_mat := ProceduralSkyMaterial.new()
	sky_mat.sky_top_color = Color(0.08, 0.2, 0.48)
	sky_mat.sky_horizon_color = Color(1.0, 0.48, 0.22)
	sky_mat.ground_bottom_color = Color(0.08, 0.05, 0.05)
	sky_mat.ground_horizon_color = Color(0.42, 0.2, 0.14)
	sky.sky_material = sky_mat
	env.background_mode = Environment.BG_SKY
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.ambient_light_energy = 0.92
	env.reflected_light_source = Environment.REFLECTION_SOURCE_SKY
	env.fog_enabled = true
	env.fog_light_color = Color(0.62, 0.36, 0.28)
	env.fog_density = 0.0028
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = 1.08
	env.glow_enabled = true
	env.glow_intensity = 0.38
	env.glow_strength = 0.95
	env.glow_bloom = 0.05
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
	moon.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS
	moon.directional_shadow_max_distance = 190.0
	add_child(moon)
	camera = Camera3D.new()
	camera.position = Vector3(-7, 3, 16)
	camera.fov = 62.0
	camera.far = 650.0
	add_child(camera)

func _build_city() -> void:
	_box(self, Vector3(0, -0.16, 0), Vector3(232, 0.3, 232), sidewalk_mat)
	# Ruas molhadas em grade, calcadas elevadas e faixas.
	for i in range(-4, 5):
		var o := float(i) * 24.0
		_box(self, Vector3(o, 0.015, 0), Vector3(11, 0.05, 224), asphalt_mat)
		_box(self, Vector3(0, 0.02, o), Vector3(224, 0.05, 11), asphalt_mat)
		for s in [-5.85, 5.85]:
			_box(self, Vector3(o + s, 0.1, 0), Vector3(0.7, 0.2, 224), _mat(Color(0.34, 0.35, 0.38), 0.45))
			_box(self, Vector3(0, 0.1, o + s), Vector3(224, 0.2, 0.7), _mat(Color(0.34, 0.35, 0.38), 0.45))
		for d in range(-10, 11):
			if d % 2 == 0:
				continue
			var p := float(d) * 10.0
			_box(self, Vector3(o - 2.7, 0.055, p), Vector3(0.22, 0.02, 3.4), _mat(Color(0.9, 0.94, 1), 0.35, 0.25))
			_box(self, Vector3(o + 2.7, 0.055, p), Vector3(0.22, 0.02, 3.4), _mat(Color(0.9, 0.94, 1), 0.35, 0.25))
			_box(self, Vector3(p, 0.06, o - 2.7), Vector3(3.4, 0.02, 0.22), _mat(Color(0.9, 0.94, 1), 0.35, 0.25))
			_box(self, Vector3(p, 0.06, o + 2.7), Vector3(3.4, 0.02, 0.22), _mat(Color(0.9, 0.94, 1), 0.35, 0.25))
		_box(self, Vector3(o - 0.28, 0.065, 0), Vector3(0.18, 0.02, 224), _mat(Color(1, 0.72, 0.12), 0.35, 0.35))
		_box(self, Vector3(o + 0.28, 0.065, 0), Vector3(0.18, 0.02, 224), _mat(Color(1, 0.72, 0.12), 0.35, 0.35))
		_box(self, Vector3(0, 0.07, o - 0.28), Vector3(224, 0.02, 0.18), _mat(Color(1, 0.72, 0.12), 0.35, 0.35))
		_box(self, Vector3(0, 0.07, o + 0.28), Vector3(224, 0.02, 0.18), _mat(Color(1, 0.72, 0.12), 0.35, 0.35))
	# Faixas de pedestres nos cruzamentos centrais.
	for gx in range(-2, 3):
		for gz in range(-2, 3):
			for s in range(-2, 3):
				_box(self, Vector3(gx * 24.0 + s * 1.7, 0.075, gz * 24.0 - 6.8), Vector3(0.9, 0.02, 2.6), _mat(Color(0.92, 0.95, 1), 0.4, 0.2))
				_box(self, Vector3(gx * 24.0 - 6.8, 0.075, gz * 24.0 + s * 1.7), Vector3(2.6, 0.02, 0.9), _mat(Color(0.92, 0.95, 1), 0.4, 0.2))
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
			var w := rng.randf_range(10.0, 13.5)
			var d := rng.randf_range(10.0, 13.5)
			var h := rng.randf_range(9.0, 24.0) # bairros baixos
			if cz < -18.0 and absf(cx) < 55.0:
				h = rng.randf_range(34.0, 72.0) # centro alto ao norte
			elif absf(cx) < 40.0 and absf(cz) < 40.0:
				h = rng.randf_range(20.0, 44.0)
			_box(self, Vector3(cx, 0.12, cz), Vector3(16.5, 0.24, 16.5), sidewalk_mat)
			_box(self, Vector3(cx, h * 0.5 + 0.2, cz), Vector3(w, h, d), facade_mats[rng.randi_range(0, facade_mats.size() - 1)])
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
	_build_la_landmarks(rng)
	_build_garage_store()
	_build_viaduct()
	_build_street_props(rng)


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
		_palm(Vector3(-72.5, 0.25, float(z)), rng.randf_range(0.9, 1.18), rng.randf_range(-0.05, 0.12))
		if abs(z + 8) > 12:
			_palm(Vector3(7.4, 0.2, float(z + 8)), rng.randf_range(0.82, 1.05), rng.randf_range(-0.08, 0.08))
		_palm(Vector3(-7.4, 0.2, float(z)), rng.randf_range(0.82, 1.05), rng.randf_range(-0.08, 0.08))
	for x in range(-48, 97, 16):
		_palm(Vector3(float(x), 0.2, 7.4), rng.randf_range(0.8, 1.0), rng.randf_range(-0.07, 0.07))
	# Posto e estacionamento de bairro, nomes proprios.
	_box(self, Vector3(36, 0.14, 36), Vector3(19, 0.22, 19), asphalt_mat)
	_box(self, Vector3(36, 5.4, 36), Vector3(15, 0.45, 11), _mat(Color(0.92, 0.9, 0.86), 0.45, 0.25))
	_box(self, Vector3(36, 5.05, 30.35), Vector3(15.2, 0.5, 0.25), _mat(Color(1, 0.42, 0.08), 0.4, 1.4))
	_sign(self, "POSTO ZERO 24H", Vector3(36, 6.35, 30.1), Color(1, 0.55, 0.12), 92)
	for dx in [-4.5, 0.0, 4.5]:
		_box(self, Vector3(36 + dx, 0.95, 36), Vector3(0.9, 1.7, 0.65), _mat(Color(0.88, 0.9, 0.92), 0.35, 0.35, 0.35))
		_box(self, Vector3(36 + dx, 1.25, 35.62), Vector3(0.62, 0.62, 0.08), _mat(Color(0.1, 0.55, 0.9), 0.25, 0.9))
	buildings.append(Rect2(29.5, 40.5, 13, 3))
	# Outdoor original e predio icone do centro.
	_cyl(self, Vector3(54, 5.0, -54), 0.28, 10.0, _mat(Color(0.18, 0.2, 0.24), 0.55, 0, 0.5))
	_box(self, Vector3(54, 11.2, -54), Vector3(13, 4.6, 0.35), _mat(Color(0.05, 0.22, 0.48), 0.35, 0.75))
	_sign(self, "MARGINAL ZERO\\nDRIFT NA CIDADE", Vector3(54, 11.2, -54.35), Color(0.85, 0.96, 1), 82)
	_box(self, Vector3(12, 39, -60), Vector3(15, 78, 15), facade_mats[2])
	_cyl(self, Vector3(12, 80.5, -60), 0.18, 5.0, _mat(Color(0.75, 0.8, 0.88), 0.35, 0.5, 0.7))
	buildings.append(Rect2(4.5, -67.5, 15, 15))

func _build_garage_store() -> void:
	# Garagem/lobby a direita da rua principal, como na imagem conceitual.
	var base := Vector3(17.5, 0, 8.0)
	_box(self, base + Vector3(0, 3.2, 0), Vector3(13, 6.4, 16), facade_mats[2])
	buildings.append(Rect2(base.x - 6.5, base.z - 8, 13, 16))
	_box(self, base + Vector3(-6.65, 2.0, 0), Vector3(0.25, 4.0, 13.5), _mat(Color(0.6, 0.84, 1), 0.08, 1.0, 0.5))
	for i in range(-2, 3):
		_box(self, base + Vector3(-6.85, 2.0, float(i) * 2.7), Vector3(0.12, 4.0, 0.18), _mat(Color(0.05, 0.08, 0.14), 0.4, 0.4))
	_box(self, base + Vector3(-6.8, 5.15, 0), Vector3(0.3, 1.25, 14.5), _mat(Color(0.03, 0.05, 0.1), 0.4, 0.35))
	_sign(self, "GARAGEM / LOBBY", base + Vector3(-7.05, 5.25, 0), Color(0.75, 0.94, 1), 104, -PI / 2.0)
	_sign(self, "MARGINAL\nZERO", base + Vector3(-7.0, 8.6, -6.2), Color(0.9, 0.97, 1), 118, -PI / 2.0)
	_box(self, base + Vector3(-7.15, 7.0, -6.2), Vector3(0.18, 4.6, 0.18), _mat(Color(0.15, 0.8, 1), 0.3, 2.2))
	var light := OmniLight3D.new()
	light.position = base + Vector3(-8.5, 4.2, 0)
	light.light_color = Color(0.45, 0.78, 1)
	light.light_energy = 1.5
	light.omni_range = 18.0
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
			var pos := Vector3(float(i) * 24.0 + 6.4, 0, float(j) * 24.0 + 6.4)
			_cyl(self, pos + Vector3(0, 3.1, 0), 0.11, 6.2, _mat(Color(0.1, 0.11, 0.14), 0.5, 0, 0.5))
			_box(self, pos + Vector3(-0.75, 6.25, 0), Vector3(1.7, 0.14, 0.14), _mat(Color(0.1, 0.11, 0.14), 0.5))
			_box(self, pos + Vector3(-1.55, 6.15, 0), Vector3(0.72, 0.18, 0.34), _mat(Color(1, 0.84, 0.55), 0.3, 2.6))
			var pool := _cyl(self, pos + Vector3(-1.55, 0.09, 0), 3.4, 0.02, _mat(Color(1, 0.78, 0.42, 0.2), 0.1, 0.9, 0.4))
			pool.material_override.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
			if (i * 3 + j) % 4 == 0:
				var light := OmniLight3D.new()
				light.position = pos + Vector3(-1.55, 5.9, 0)
				light.light_color = Color(1, 0.8, 0.52)
				light.light_energy = 0.85
				light.omni_range = 15.0
				add_child(light)
	for i in range(46):
		var side := 1.0 if i % 2 == 0 else -1.0
		var pos := Vector3(side * rng.randf_range(7.2, 8.2), 0, rng.randf_range(-96, 96))
		if i % 3 == 0:
			pos = Vector3(rng.randf_range(-96, 96), 0, side * rng.randf_range(7.2, 8.2))
		_box(self, pos + Vector3(0, 0.32, 0), Vector3(1.5, 0.64, 1.5), _mat(Color(0.22, 0.23, 0.26), 0.6))
		_cyl(self, pos + Vector3(0, 1.65, 0), 0.14, 2.1, _mat(Color(0.16, 0.1, 0.06), 0.9))
		_sphere(self, pos + Vector3(0, 3.35, 0), rng.randf_range(1.15, 1.55), _mat(Color(0.035, 0.16, 0.07), 0.95))
		_sphere(self, pos + Vector3(0.55, 2.85, 0.3), 0.9, _mat(Color(0.05, 0.2, 0.09), 0.95))
	for i in range(18):
		var pos := Vector3(rng.randf_range(-90, 90), 0, rng.randf_range(-90, 90))
		pos.x = roundf(pos.x / 24.0) * 24.0 + rng.randf_range(-4.5, 4.5)
		var cone := _cyl(self, pos + Vector3(0, 0.42, 0), 0.3, 0.84, _mat(Color(1, 0.42, 0.08), 0.55, 0.25))
		cone.scale = Vector3(1, 1, 1)
		_box(self, pos + Vector3(0, 0.48, 0), Vector3(0.46, 0.14, 0.46), _mat(Color(1, 1, 1), 0.4, 0.35))
	# Semaforos.
	for gx in [-48.0, 0.0, 48.0]:
		for gz in [-48.0, 0.0, 48.0]:
			var pos := Vector3(gx + 6.2, 0, gz + 6.2)
			_cyl(self, pos + Vector3(0, 2.5, 0), 0.1, 5.0, _mat(Color(0.08, 0.09, 0.11), 0.5))
			_box(self, pos + Vector3(0, 5.15, 0), Vector3(0.42, 1.15, 0.42), _mat(Color(0.03, 0.04, 0.06), 0.5))
			_sphere(self, pos + Vector3(0, 5.5, -0.24), 0.13, _mat(Color(1, 0.12, 0.1), 0.3, 1.8))
			_sphere(self, pos + Vector3(0, 5.15, -0.24), 0.13, _mat(Color(1, 0.75, 0.15), 0.3, 0.7))
			_sphere(self, pos + Vector3(0, 4.8, -0.24), 0.13, _mat(Color(0.15, 1, 0.4), 0.3, 2.2))

# ------------------------------------------------------------------ carro/pessoas
func _build_car() -> void:
	car = Node3D.new()
	car.name = "KazeCoupe34"
	car.position = Vector3(0, 0, 10)
	add_child(car)
	var scene := load("res://assets/kaze-coupe-34.glb") as PackedScene
	if scene != null:
		var model := scene.instantiate() as Node3D
		model.scale = Vector3.ONE * 2.3
		model.position = Vector3(0, 0.76, 0)
		model.rotation.y = PI
		car.add_child(model)
	else:
		_box(car, Vector3(0, 0.48, 0), Vector3(1.85, 0.52, 4.45), _mat(Color(0.05, 0.16, 0.85), 0.25, 0, 0.6))
		_box(car, Vector3(0, 0.82, 0.2), Vector3(1.6, 0.48, 2.0), _mat(Color(0.04, 0.07, 0.13), 0.15, 0, 0.4))
	# Placa propria, neon lateral e underglow.
	_box(car, Vector3(0, 0.52, 2.31), Vector3(0.72, 0.24, 0.04), _mat(Color(0.92, 0.94, 0.96), 0.35, 0.35))
	_sign(car, "MZ 0-199X", Vector3(0, 0.52, 2.35), Color(0.05, 0.08, 0.16), 42)
	for side in [-0.96, 0.96]:
		var strip_mat := _mat(PAINTS[paint_index], 0.3, 1.7)
		neon_mats.append(strip_mat)
		_box(car, Vector3(side, 0.34, 0), Vector3(0.045, 0.1, 3.65), strip_mat)
	underglow = OmniLight3D.new()
	underglow.position = Vector3(0, 0.28, 0)
	underglow.light_color = PAINTS[paint_index]
	underglow.light_energy = 1.15
	underglow.omni_range = 4.2
	car.add_child(underglow)
	for side in [-0.62, 0.62]:
		_box(car, Vector3(side, 0.58, -2.29), Vector3(0.5, 0.19, 0.07), _mat(Color(1, 0.95, 0.8), 0.25, 2.0))
		var tail := _mat(Color(1, 0.07, 0.12), 0.3, 2.2).duplicate() as StandardMaterial3D
		tail_mats.append(tail)
		_box(car, Vector3(side, 0.63, 2.29), Vector3(0.56, 0.2, 0.07), tail)
		var head := SpotLight3D.new()
		head.position = Vector3(side, 0.62, -2.24)
		head.rotation_degrees = Vector3(-5, 0, 0)
		head.light_color = Color(1, 0.93, 0.76)
		head.light_energy = 2.0
		head.spot_range = 36.0
		head.spot_angle = 23.0
		head.spot_attenuation = 1.15
		head.shadow_enabled = side < 0.0
		car.add_child(head)
	var positions := [Vector3(-0.88, 0.34, -1.45), Vector3(0.88, 0.34, -1.45), Vector3(-0.88, 0.34, 1.45), Vector3(0.88, 0.34, 1.45)]
	for index in positions.size():
		var pivot := Node3D.new()
		pivot.position = positions[index]
		car.add_child(pivot)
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
	# Fumaca de drift simples.
	var smoke := GPUParticles3D.new()
	smoke.amount = 42
	smoke.lifetime = 0.85
	smoke.position = Vector3(0, 0.25, 1.7)
	var pm := ParticleProcessMaterial.new()
	pm.direction = Vector3(0, 1, 1)
	pm.spread = 32.0
	pm.initial_velocity_min = 1.2
	pm.initial_velocity_max = 3.2
	pm.gravity = Vector3(0, 0.7, 0)
	pm.scale_min = 0.45
	pm.scale_max = 1.15
	pm.color = Color(0.82, 0.86, 0.92, 0.34)
	smoke.process_material = pm
	var quad := QuadMesh.new()
	quad.size = Vector2(0.85, 0.85)
	var qm := StandardMaterial3D.new()
	qm.albedo_color = Color(0.82, 0.86, 0.92, 0.3)
	qm.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	qm.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	qm.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	quad.material = qm
	smoke.draw_pass_1 = quad
	smoke.emitting = true
	car.add_child(smoke)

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
	for i in range(10):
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
	model.position = Vector3(2.65, 0.02, 11.4)
	model.rotation.y = -0.65
	person_anchor.add_child(model)
	var player := model.find_child("AnimationPlayer", true, false) as AnimationPlayer
	if player != null:
		for n in player.get_animation_list():
			if String(n).to_lower().contains("parado"):
				player.get_animation(n).loop_mode = Animation.LOOP_LINEAR
				player.play(n)
				break

func _update_people(delta: float) -> void:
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
	for i in range(10):
		var node := _simple_car(colors[i % colors.size()])
		var vertical := i % 2 == 0
		var road := float(rng.randi_range(-3, 3)) * 24.0
		var dir := 1.0 if i % 4 < 2 else -1.0
		var lane := road + (2.7 if dir > 0.0 else -2.7)
		var start := rng.randf_range(-92, 92)
		if vertical:
			node.position = Vector3(lane, 0, start)
			node.rotation.y = PI if dir > 0.0 else 0.0
		else:
			node.position = Vector3(start, 0, lane)
			node.rotation.y = -PI / 2.0 if dir > 0.0 else PI / 2.0
		add_child(node)
		traffic.append({"node": node, "vertical": vertical, "dir": dir, "speed": rng.randf_range(7.0, 12.0)})
	# Oponentes da corrida em circuito retangular.
	for i in range(3):
		var node := _simple_car(colors[(i + 2) % colors.size()])
		add_child(node)
		opponents.append({"node": node, "t": float(i) * 0.16, "speed": 0.018 + float(i) * 0.0022})

func _update_traffic(delta: float) -> void:
	for t in traffic:
		var node: Node3D = t.node
		if t.vertical:
			node.global_position.z += t.dir * t.speed * delta
			if absf(node.global_position.z) > 108.0:
				node.global_position.z = -108.0 * t.dir
		else:
			node.global_position.x += t.dir * t.speed * delta
			if absf(node.global_position.x) > 108.0:
				node.global_position.x = -108.0 * t.dir
	for o in opponents:
		o.t = fmod(float(o.t) + float(o.speed) * delta * (1.0 if race_mode else 0.35), 1.0)
		var tt: float = o.t
		var node: Node3D = o.node
		var corners := [Vector3(48, 0, -48), Vector3(48, 0, 48), Vector3(-48, 0, 48), Vector3(-48, 0, -48)]
		var seg := int(tt * 4.0) % 4
		var f := fmod(tt * 4.0, 1.0)
		var a: Vector3 = corners[seg]
		var b: Vector3 = corners[(seg + 1) % 4]
		node.global_position = a.lerp(b, f) + Vector3(2.7, 0, 0)
		node.look_at(node.global_position + (b - a).normalized(), Vector3.UP)
		node.rotate_y(PI)

func _build_checkpoint() -> void:
	checkpoint_node = Node3D.new()
	add_child(checkpoint_node)
	var torus := TorusMesh.new()
	torus.inner_radius = 3.4
	torus.outer_radius = 3.85
	torus.rings = 40
	torus.ring_segments = 12
	var inst := MeshInstance3D.new()
	inst.mesh = torus
	inst.material_override = _mat(Color(1, 0.55, 0.1), 0.3, 2.4)
	checkpoint_node.add_child(inst)
	_sign(checkpoint_node, "CHECKPOINT", Vector3(0, 4.6, 0), Color(1, 0.72, 0.2), 72)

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
	engine_player = AudioStreamPlayer.new()
	engine_player.stream = _make_wav("engine")
	engine_player.volume_db = -18.0
	add_child(engine_player)
	drift_player = AudioStreamPlayer.new()
	drift_player.stream = _make_wav("drift")
	drift_player.volume_db = -28.0
	add_child(drift_player)
	beep_player = AudioStreamPlayer.new()
	beep_player.stream = _make_wav("beep")
	beep_player.volume_db = -8.0
	add_child(beep_player)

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
	return s

func _ui_button(parent: Control, text: String, font_size := 28) -> Button:
	var b := Button.new()
	b.text = text
	b.custom_minimum_size = Vector2(0, 64)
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
	_place(panel, 0, 0.5, 0, 0.5, 28, -250, 392, 250)
	parent.add_child(panel)
	var box := VBoxContainer.new()
	box.add_theme_constant_override("separation", 12)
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
	profile_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	profile_label.add_theme_font_size_override("font_size", 25)
	profile_label.add_theme_color_override("font_color", Color.WHITE)
	_place(profile_label, 1, 0, 1, 0, -430, 18, -28, 104)
	root.add_child(profile_label)
	objective_label = Label.new()
	objective_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	objective_label.add_theme_font_size_override("font_size", 24)
	objective_label.add_theme_color_override("font_color", Color(0.88, 0.96, 1))
	_place(objective_label, 0.5, 0, 0.5, 0, -260, 14, 260, 92)
	root.add_child(objective_label)
	popup_label = Label.new()
	popup_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	popup_label.add_theme_font_size_override("font_size", 46)
	popup_label.add_theme_color_override("font_color", Color(1, 0.78, 0.25))
	_place(popup_label, 0.5, 0.28, 0.5, 0.28, -420, 0, 420, 70)
	root.add_child(popup_label)
	# Lobby esquerdo igual ao padrao da imagem.
	lobby_ui = Control.new()
	lobby_ui.set_anchors_preset(Control.PRESET_FULL_RECT)
	lobby_ui.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(lobby_ui)
	var lobby_box := _panel(lobby_ui, "MARGINAL ZERO")
	var street := Label.new()
	street.text = "Av. Marginal Leste\nMundo aberto - Drift - 24h"
	street.add_theme_font_size_override("font_size", 21)
	street.add_theme_color_override("font_color", Color(0.78, 0.9, 1))
	lobby_box.add_child(street)
	_ui_button(lobby_box, ">  CONTINUAR", 32).pressed.connect(func(): _start_drive(false))
	_ui_button(lobby_box, "GARAGEM").pressed.connect(func(): _set_state("garage"))
	_ui_button(lobby_box, "PERSONAGEM").pressed.connect(func(): _set_state("person"))
	_ui_button(lobby_box, "CORRIDA").pressed.connect(func(): _start_drive(true))
	_ui_button(lobby_box, "MAPA / OBJETIVO").pressed.connect(func(): _popup("CHECKPOINT LARANJA NO MINIMAPA"))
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
	_ui_button(garage_box, "NEON / PINTURA").pressed.connect(func(): _buy("paint"))
	_ui_button(garage_box, "MOTOR +").pressed.connect(func(): _buy("engine"))
	_ui_button(garage_box, "PNEUS DRIFT +").pressed.connect(func(): _buy("tire"))
	_ui_button(garage_box, "NITRO +").pressed.connect(func(): _buy("nitro"))
	_ui_button(garage_box, "PARA A CIDADE", 30).pressed.connect(func(): _start_drive(false))
	_ui_button(garage_box, "VOLTAR").pressed.connect(func(): _set_state("lobby"))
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
	_ui_button(person_box, "VOLTAR").pressed.connect(func(): _set_state("lobby"))
	_build_drive_ui(root)
	_refresh_profile()
	_refresh_garage()

func _build_drive_ui(root: Control) -> void:
	drive_ui = Control.new()
	drive_ui.set_anchors_preset(Control.PRESET_FULL_RECT)
	drive_ui.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(drive_ui)
	minimap = MiniMap.new()
	_place(minimap, 0, 0, 0, 0, 24, 20, 274, 270)
	minimap.mouse_filter = Control.MOUSE_FILTER_IGNORE
	drive_ui.add_child(minimap)
	var street := Label.new()
	street.text = "Av. Marginal Leste"
	street.add_theme_font_size_override("font_size", 22)
	street.add_theme_color_override("font_color", Color.WHITE)
	_place(street, 0, 0, 0, 0, 28, 276, 300, 310)
	drive_ui.add_child(street)
	tach = Tach.new()
	_place(tach, 1, 1, 1, 1, -560, -360, -240, -40)
	tach.mouse_filter = Control.MOUSE_FILTER_IGNORE
	drive_ui.add_child(tach)
	drift_label = Label.new()
	drift_label.add_theme_font_size_override("font_size", 30)
	drift_label.add_theme_color_override("font_color", Color(0.35, 0.9, 1))
	_place(drift_label, 1, 1, 1, 1, -820, -190, -570, -95)
	drive_ui.add_child(drift_label)
	race_label = Label.new()
	race_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	race_label.add_theme_font_size_override("font_size", 27)
	race_label.add_theme_color_override("font_color", Color(1, 0.85, 0.4))
	_place(race_label, 0.5, 0, 0.5, 0, -300, 96, 300, 140)
	drive_ui.add_child(race_label)
	_touch_button("<", 28, -238, 118, 118, "left", 54)
	_touch_button(">", 162, -238, 118, 118, "right", 54)
	_touch_button("CAMERA", 28, -352, 118, 82, "camera", 20)
	_touch_button("FAROL", 162, -352, 118, 82, "light", 20)
	_touch_button("GAS", -150, -430, 122, 150, "gas", 30)
	_touch_button("DRIFT", -150, -268, 122, 118, "drift", 25)
	_touch_button("FREIO", -286, -238, 122, 118, "brake", 25)
	_touch_button("NITRO", -286, -372, 122, 104, "nitro", 25)
	var pause := Button.new()
	pause.text = "II"
	pause.add_theme_font_size_override("font_size", 30)
	pause.add_theme_stylebox_override("normal", _style(Color(0.01, 0.06, 0.14, 0.82), Color(0.4, 0.85, 1), 40))
	_place(pause, 1, 0, 1, 0, -96, 112, -24, 184)
	pause.pressed.connect(func(): _set_state("lobby"))
	drive_ui.add_child(pause)

func _touch_button(text: String, x: float, y: float, w: float, h: float, action: String, font_size: int) -> void:
	var b := Button.new()
	b.text = text
	b.add_theme_font_size_override("font_size", font_size)
	b.add_theme_color_override("font_color", Color.WHITE)
	b.add_theme_stylebox_override("normal", _style(Color(0.02, 0.1, 0.24, 0.62), Color(0.35, 0.85, 1, 0.9), 34, 2))
	b.add_theme_stylebox_override("pressed", _style(Color(0.95, 0.45, 0.06, 0.88), Color(1, 0.82, 0.35), 34, 3))
	b.add_theme_stylebox_override("hover", _style(Color(0.03, 0.18, 0.4, 0.72), Color(0.55, 0.92, 1), 34, 2))
	if x >= 0.0:
		_place(b, 0, 1, 0, 1, x, y, x + w, y + h)
	else:
		_place(b, 1, 1, 1, 1, x, y, x + w, y + h)
	b.button_down.connect(func(): _set_touch(action, true))
	b.button_up.connect(func(): _set_touch(action, false))
	drive_ui.add_child(b)

func _set_touch(action: String, pressed: bool) -> void:
	if touch.has(action):
		touch[action] = pressed
	elif pressed and action == "camera":
		cam_heading = heading + PI
		_popup("CAMERA")
	elif pressed and action == "light":
		_popup("FAROL LIGADO")

func _set_state(next: String) -> void:
	state = next
	lobby_ui.visible = next == "lobby"
	garage_ui.visible = next == "garage"
	person_ui.visible = next == "person"
	drive_ui.visible = next == "drive"
	if next != "drive":
		velocity = Vector3.ZERO
		for k in touch.keys():
			touch[k] = false
		if engine_player != null:
			engine_player.stop()
		if drift_player != null:
			drift_player.stop()
	_refresh_profile()
	_refresh_garage()

func _start_drive(race: bool) -> void:
	race_mode = race
	race_time = 0.0
	checkpoint_index = 0
	_set_state("drive")
	cam_heading = heading
	if engine_player != null and not engine_player.playing:
		engine_player.play()
	if drift_player != null and not drift_player.playing:
		drift_player.play()
	_popup("CORRIDA: SIGA OS CHECKPOINTS" if race else "MUNDO ABERTO")

func _buy(kind: String) -> void:
	var cost := 0
	match kind:
		"paint":
			cost = 600
			if credits >= cost:
				paint_index = (paint_index + 1) % PAINTS.size()
				for m in neon_mats:
					m.albedo_color = PAINTS[paint_index]
					m.emission = PAINTS[paint_index]
				underglow.light_color = PAINTS[paint_index]
		"engine":
			cost = 1800 + engine_level * 1400
			if credits >= cost and engine_level < 5:
				engine_level += 1
			else:
				cost = 0
		"tire":
			cost = 1200 + tire_level * 1000
			if credits >= cost and tire_level < 5:
				tire_level += 1
			else:
				cost = 0
		"nitro":
			cost = 1000 + nitro_level * 900
			if credits >= cost and nitro_level < 5:
				nitro_level += 1
			else:
				cost = 0
	if cost > 0 and credits >= cost:
		credits -= cost
		_popup("MELHORIA APLICADA")
		_beep()
	else:
		_popup("SEM CREDITOS OU MAXIMO")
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
		profile_label.text = "junior9yz   NV. %d\n$ %s    XP %d/500" % [level, _money(credits), xp]

func _refresh_garage() -> void:
	if garage_label != null:
		garage_label.text = "Kaze Coupe 34\nMotor %d/5  Pneus %d/5  Nitro %d/5\nCreditos $%s - sem paywall" % [engine_level, tire_level, nitro_level, _money(credits)]

func _money(value: int) -> String:
	var s := str(value)
	var out := ""
	while s.length() > 3:
		out = "." + s.right(3) + out
		s = s.left(s.length() - 3)
	return s + out

func _popup(text: String) -> void:
	if popup_label != null:
		popup_label.text = text
		popup_label.modulate.a = 1.0

func _load_save() -> void:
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
