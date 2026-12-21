extends Node3D
## Marginal Zero - teste Godot
## Cidade, carro dirigivel com drift basico, camera atras e HUD touch.
## Cidade/HUD por codigo; carro 3D CC0 em assets/kaze-coupe-34.glb.

var car: Node3D
var camera: Camera3D
var wheel_spinners: Array[Node3D] = []
var front_pivots: Array[Node3D] = []
var buildings: Array[Rect2] = []

var velocity: Vector3 = Vector3.ZERO
var heading: float = 0.0
var steer_visual: float = 0.0

var touch_gas := false
var touch_brake := false
var touch_left := false
var touch_right := false
var touch_drift := false

var speed_label: Label
var drift_label: Label

const MAX_SPEED := 42.0
const ACCEL := 24.0
const BRAKE := 34.0
const REVERSE_MAX := 10.0
const CITY_LIMIT := 96.0


func _ready() -> void:
	_build_environment()
	_build_city()
	_build_car()
	_build_hud()


func _physics_process(delta: float) -> void:
	var throttle := 0.0
	var steering := 0.0
	var drifting := touch_drift

	if touch_gas or Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP):
		throttle += 1.0
	if touch_brake or Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN):
		throttle -= 1.0
	if touch_left or Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT):
		steering += 1.0
	if touch_right or Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT):
		steering -= 1.0
	if Input.is_key_pressed(KEY_SPACE):
		drifting = true

	var forward := -car.global_transform.basis.z
	forward.y = 0.0
	forward = forward.normalized()
	var right := car.global_transform.basis.x
	right.y = 0.0
	right = right.normalized()

	var forward_speed := velocity.dot(forward)
	var lateral_speed := velocity.dot(right)

	# Direcao: vira mais com velocidade, e muito mais no drift.
	var speed_factor := clampf(absf(forward_speed) / 12.0, 0.0, 1.0)
	var turn_rate := lerpf(1.15, 2.05, 1.0 if drifting else 0.0)
	if absf(forward_speed) > 0.4:
		heading += steering * turn_rate * speed_factor * delta * signf(forward_speed)
	car.rotation.y = heading
	steer_visual = lerpf(steer_visual, steering * 0.45, delta * 10.0)

	# Recalcula os eixos depois de virar.
	forward = -car.global_transform.basis.z
	forward.y = 0.0
	forward = forward.normalized()
	right = car.global_transform.basis.x
	right.y = 0.0
	right = right.normalized()
	forward_speed = velocity.dot(forward)
	lateral_speed = velocity.dot(right)

	if throttle > 0.0:
		forward_speed += ACCEL * throttle * delta
	elif throttle < 0.0:
		if forward_speed > 0.5:
			forward_speed -= BRAKE * delta
		else:
			forward_speed -= ACCEL * 0.55 * delta
	else:
		forward_speed = move_toward(forward_speed, 0.0, 7.0 * delta)

	forward_speed = clampf(forward_speed, -REVERSE_MAX, MAX_SPEED)

	# Drift: com o botao apertado, a aderencia lateral cai e o carro desliza.
	var grip := 1.35 if drifting else 8.5
	lateral_speed = move_toward(lateral_speed, 0.0, grip * absf(lateral_speed) * delta + grip * delta)
	if drifting and absf(steering) > 0.1 and absf(forward_speed) > 6.0:
		lateral_speed += -steering * 5.5 * delta

	velocity = forward * forward_speed + right * lateral_speed
	car.global_position += velocity * delta
	car.global_position.y = 0.0
	car.global_position.x = clampf(car.global_position.x, -CITY_LIMIT, CITY_LIMIT)
	car.global_position.z = clampf(car.global_position.z, -CITY_LIMIT, CITY_LIMIT)
	_resolve_building_collision()

	# Rodas girando e esterçando.
	for spinner in wheel_spinners:
		spinner.rotation.x += forward_speed * delta / 0.34
	for pivot in front_pivots:
		pivot.rotation.y = steer_visual

	# Camera atras do carro, suave.
	var desired := car.global_position - forward * 9.5 + Vector3.UP * 4.2
	camera.global_position = camera.global_position.lerp(desired, clampf(delta * 5.0, 0.0, 1.0))
	camera.look_at(car.global_position + forward * 7.0 + Vector3.UP * 1.2, Vector3.UP)

	var kmh := int(round(absf(forward_speed) * 3.6))
	speed_label.text = "%d km/h" % kmh
	var drift_angle := 0
	if velocity.length() > 4.0:
		drift_angle = int(round(rad_to_deg(forward.angle_to(velocity.normalized()))))
	drift_label.text = "DRIFT %d°" % drift_angle if drift_angle > 12 else ""


func _resolve_building_collision() -> void:
	var p := Vector2(car.global_position.x, car.global_position.z)
	for rect in buildings:
		var grown := rect.grow(1.1)
		if grown.has_point(p):
			var left := absf(p.x - grown.position.x)
			var right_d := absf(p.x - (grown.position.x + grown.size.x))
			var top := absf(p.y - grown.position.y)
			var bottom := absf(p.y - (grown.position.y + grown.size.y))
			var nearest := minf(minf(left, right_d), minf(top, bottom))
			if nearest == left:
				car.global_position.x = grown.position.x
			elif nearest == right_d:
				car.global_position.x = grown.position.x + grown.size.x
			elif nearest == top:
				car.global_position.z = grown.position.y
			else:
				car.global_position.z = grown.position.y + grown.size.y
			velocity *= 0.35


# ---------------------------------------------------------------- construcao

func _material(color: Color, roughness: float = 0.85, emission: float = 0.0) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = roughness
	if emission > 0.0:
		mat.emission_enabled = true
		mat.emission = color
		mat.emission_energy_multiplier = emission
	return mat


func _box(parent: Node, pos: Vector3, size: Vector3, color: Color, emission: float = 0.0) -> MeshInstance3D:
	var mesh := BoxMesh.new()
	mesh.size = size
	var instance := MeshInstance3D.new()
	instance.mesh = mesh
	instance.position = pos
	instance.material_override = _material(color, 0.85, emission)
	parent.add_child(instance)
	return instance


func _build_environment() -> void:
	var world_env := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color(0.04, 0.07, 0.15)
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.45, 0.55, 0.8)
	env.ambient_light_energy = 0.55
	env.fog_enabled = true
	env.fog_light_color = Color(0.08, 0.11, 0.2)
	env.fog_density = 0.006
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = 1.12
	env.tonemap_white = 1.05
	env.glow_enabled = true
	env.glow_intensity = 0.55
	env.glow_strength = 1.05
	env.glow_bloom = 0.08
	env.adjustment_enabled = true
	env.adjustment_brightness = 1.04
	env.adjustment_contrast = 1.08
	env.adjustment_saturation = 1.14
	world_env.environment = env
	add_child(world_env)

	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-38.0, -35.0, 0.0)
	sun.light_color = Color(1.0, 0.72, 0.48)
	sun.light_energy = 0.85
	sun.shadow_enabled = true
	sun.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS
	sun.directional_shadow_max_distance = 140.0
	sun.shadow_bias = 0.04
	add_child(sun)

	camera = Camera3D.new()
	camera.position = Vector3(0.0, 4.2, 10.0)
	camera.fov = 68.0
	camera.far = 420.0
	add_child(camera)


func _build_city() -> void:
	# Chao / calcadas
	_box(self, Vector3(0.0, -0.11, 0.0), Vector3(220.0, 0.2, 220.0), Color(0.16, 0.17, 0.2))

	# Ruas em grade a cada 24 metros.
	for i in range(-4, 5):
		var offset := float(i) * 24.0
		_box(self, Vector3(offset, 0.01, 0.0), Vector3(10.0, 0.04, 210.0), Color(0.05, 0.05, 0.07))
		_box(self, Vector3(0.0, 0.012, offset), Vector3(210.0, 0.04, 10.0), Color(0.05, 0.05, 0.07))
		# Faixas centrais amarelas
		_box(self, Vector3(offset, 0.04, 0.0), Vector3(0.28, 0.03, 210.0), Color(0.95, 0.75, 0.15))
		_box(self, Vector3(0.0, 0.042, offset), Vector3(210.0, 0.03, 0.28), Color(0.95, 0.75, 0.15))

	# Predios nos quarteiroes, com janelas acesas simples.
	var rng := RandomNumberGenerator.new()
	rng.seed = 20261221
	var palette: Array[Color] = [
		Color(0.32, 0.3, 0.38), Color(0.42, 0.34, 0.3), Color(0.26, 0.32, 0.42),
		Color(0.45, 0.4, 0.34), Color(0.3, 0.36, 0.34), Color(0.5, 0.38, 0.42),
	]
	for gx in range(-4, 4):
		for gz in range(-4, 4):
			var cx := float(gx) * 24.0 + 12.0
			var cz := float(gz) * 24.0 + 12.0
			if absf(cx) < 14.0 and absf(cz) < 14.0:
				continue
			var w := rng.randf_range(9.0, 13.0)
			var d := rng.randf_range(9.0, 13.0)
			var h := rng.randf_range(10.0, 34.0)
			var color: Color = palette[rng.randi_range(0, palette.size() - 1)]
			_box(self, Vector3(cx, h * 0.5, cz), Vector3(w, h, d), color)
			buildings.append(Rect2(cx - w * 0.5, cz - d * 0.5, w, d))
			# Janelas: faixas emissivas na fachada.
			var floors := int(h / 3.2)
			for f in range(1, floors):
				if rng.randf() < 0.55:
					_box(self, Vector3(cx, float(f) * 3.2, cz - d * 0.5 - 0.06),
						Vector3(w * 0.78, 0.75, 0.08), Color(1.0, 0.78, 0.42), 1.4)

	# Postes com luz nos cruzamentos principais.
	for i in range(-3, 4):
		for j in range(-3, 4):
			var pos := Vector3(float(i) * 24.0 + 5.6, 0.0, float(j) * 24.0 + 5.6)
			_box(self, pos + Vector3(0.0, 2.6, 0.0), Vector3(0.18, 5.2, 0.18), Color(0.12, 0.12, 0.14))
			_box(self, pos + Vector3(0.0, 5.3, 0.0), Vector3(0.55, 0.22, 0.55), Color(1.0, 0.82, 0.5), 2.2)
			if (i + j) % 3 == 0:
				var light := OmniLight3D.new()
				light.position = pos + Vector3(0.0, 5.1, 0.0)
				light.light_color = Color(1.0, 0.8, 0.52)
				light.light_energy = 0.7
				light.omni_range = 13.0
				add_child(light)


func _build_car() -> void:
	car = Node3D.new()
	car.name = "Carro"
	car.position = Vector3(0.0, 0.0, 8.0)
	add_child(car)

	var paint := Color(0.75, 0.08, 0.22)
	# Carro 3D CC0 com textura PBR embutida (creditos em assets/CREDITOS.md).
	# Bounds medidos: 1.03 x 0.65 x 1.90, frente em +Z; escala 2.3 e giro PI
	# deixam 2.37 x 1.50 x 4.37 com a frente em -Z, igual a fisica.
	var car_scene := load("res://assets/kaze-coupe-34.glb") as PackedScene
	if car_scene != null:
		var model := car_scene.instantiate() as Node3D
		model.name = "KazeCoupe34"
		model.scale = Vector3.ONE * 2.3
		model.position = Vector3(0.0, 0.76, 0.0)
		model.rotation.y = PI
		car.add_child(model)
	else:
		_box(car, Vector3(0.0, 0.48, 0.0), Vector3(1.85, 0.52, 4.45), paint)
		_box(car, Vector3(0.0, 0.78, 0.25), Vector3(1.62, 0.48, 2.05), Color(0.08, 0.1, 0.16))
		_box(car, Vector3(0.0, 0.36, -2.18), Vector3(1.9, 0.34, 0.35), paint)
	# Faixa lateral neon
	_box(car, Vector3(-0.94, 0.42, 0.0), Vector3(0.04, 0.12, 3.7), Color(0.1, 0.85, 1.0), 1.8)
	_box(car, Vector3(0.94, 0.42, 0.0), Vector3(0.04, 0.12, 3.7), Color(0.1, 0.85, 1.0), 1.8)

	# Farois e lanternas
	for side in [-0.62, 0.62]:
		_box(car, Vector3(side, 0.58, -2.28), Vector3(0.48, 0.2, 0.08), Color(1.0, 0.95, 0.78), 3.0)
		_box(car, Vector3(side, 0.62, 2.28), Vector3(0.52, 0.18, 0.08), Color(1.0, 0.08, 0.12), 2.4)
		var headlight := SpotLight3D.new()
		headlight.position = Vector3(side, 0.62, -2.25)
		headlight.rotation_degrees = Vector3(-4.0, 0.0, 0.0)
		headlight.light_color = Color(1.0, 0.93, 0.75)
		headlight.light_energy = 2.4
		headlight.spot_range = 34.0
		headlight.spot_angle = 26.0
		headlight.shadow_enabled = side < 0.0
		car.add_child(headlight)

	# Rodas
	var wheel_positions: Array[Vector3] = [
		Vector3(-0.88, 0.34, -1.45), Vector3(0.88, 0.34, -1.45),
		Vector3(-0.88, 0.34, 1.45), Vector3(0.88, 0.34, 1.45),
	]
	for index in wheel_positions.size():
		var pivot := Node3D.new()
		pivot.position = wheel_positions[index]
		car.add_child(pivot)
		var tire_mesh := CylinderMesh.new()
		tire_mesh.top_radius = 0.34
		tire_mesh.bottom_radius = 0.34
		tire_mesh.height = 0.3
		var tire := MeshInstance3D.new()
		tire.mesh = tire_mesh
		tire.rotation_degrees = Vector3(0.0, 0.0, 90.0)
		tire.material_override = _material(Color(0.03, 0.03, 0.04), 0.95)
		var spinner := Node3D.new()
		pivot.add_child(spinner)
		spinner.add_child(tire)
		var hub_mesh := CylinderMesh.new()
		hub_mesh.top_radius = 0.18
		hub_mesh.bottom_radius = 0.18
		hub_mesh.height = 0.32
		var hub := MeshInstance3D.new()
		hub.mesh = hub_mesh
		hub.rotation_degrees = Vector3(0.0, 0.0, 90.0)
		hub.material_override = _material(Color(0.75, 0.78, 0.85), 0.35)
		spinner.add_child(hub)
		wheel_spinners.append(spinner)
		if index < 2:
			front_pivots.append(pivot)



func _build_hud() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)

	var title := Label.new()
	title.text = "MARGINAL ZERO"
	title.position = Vector2(18.0, 12.0)
	title.add_theme_font_size_override("font_size", 30)
	layer.add_child(title)

	speed_label = Label.new()
	speed_label.text = "0 km/h"
	speed_label.set_anchors_preset(Control.PRESET_CENTER_BOTTOM)
	speed_label.position = Vector2(-70.0, -92.0)
	speed_label.add_theme_font_size_override("font_size", 38)
	layer.add_child(speed_label)

	drift_label = Label.new()
	drift_label.set_anchors_preset(Control.PRESET_CENTER_TOP)
	drift_label.position = Vector2(-80.0, 54.0)
	drift_label.add_theme_font_size_override("font_size", 34)
	drift_label.add_theme_color_override("font_color", Color(1.0, 0.72, 0.2))
	layer.add_child(drift_label)

	_add_button(layer, "◀", Vector2(22.0, -150.0), Control.PRESET_BOTTOM_LEFT, "left")
	_add_button(layer, "▶", Vector2(142.0, -150.0), Control.PRESET_BOTTOM_LEFT, "right")
	_add_button(layer, "DRIFT", Vector2(22.0, -252.0), Control.PRESET_BOTTOM_LEFT, "drift")
	_add_button(layer, "FREIO", Vector2(-262.0, -150.0), Control.PRESET_BOTTOM_RIGHT, "brake")
	_add_button(layer, "ACELERA", Vector2(-142.0, -196.0), Control.PRESET_BOTTOM_RIGHT, "gas")


func _add_button(layer: CanvasLayer, text: String, offset: Vector2, preset: Control.LayoutPreset, action: String) -> void:
	var button := Button.new()
	button.text = text
	button.custom_minimum_size = Vector2(108.0, 92.0)
	button.set_anchors_preset(preset)
	button.position = offset
	button.size = Vector2(108.0, 92.0)
	button.modulate = Color(1.0, 1.0, 1.0, 0.82)
	button.add_theme_font_size_override("font_size", 22)
	button.button_down.connect(func() -> void: _set_touch(action, true))
	button.button_up.connect(func() -> void: _set_touch(action, false))
	layer.add_child(button)


func _set_touch(action: String, pressed: bool) -> void:
	match action:
		"gas":
			touch_gas = pressed
		"brake":
			touch_brake = pressed
		"left":
			touch_left = pressed
		"right":
			touch_right = pressed
		"drift":
			touch_drift = pressed
