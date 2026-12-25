extends Node3D
class_name CarAudioVfx

## Áudio procedural e VFX de pneu do Marginal Zero (Godot 4.8, mobile).
##
## O que faz, sem nenhum arquivo de áudio externo:
## - Motor, pneu, blow-off (válvula de alívio), estalos de redução/troca e
##   batida, todos gerados em código como WAV PCM 16-bit no setup.
## - Pitch/volume do motor por RPM + carga; pneu proporcional ao slip;
##   blow-off ao soltar o acelerador em alta rotação/boost; estalos em
##   redução de marcha (automático) ou via notify_shift().
## - Fumaça GPUParticles3D nas rodas traseiras e marcas de pneu com pool
##   pré-alocado em MultiMesh (fade e reuso, zero nós criados no loop).
##
## Integração esperada (feita pelo main):
## 1. Adicionar o nó à cena (filho do carro ou da cena, tanto faz: emissores
##    e marcas são top_level e seguem as posições calculadas aqui).
## 2. setup(physics) uma vez; set_active(true) na corrida e
##    set_active(false) em menu/garagem para parar sons e partículas.
## 3. Opcional: set_wheel_pivots([...]) com os pivôs reais das rodas
##    (ordem [dianteira esq., dianteira dir., traseira esq., traseira dir.])
##    e notify_impact(forca) nas colisões.
##
## Telemetria: lida da física com get() seguro. Os nomes de propriedade são
## resolvidos uma vez no setup a partir de listas de apelidos (rpm /
## engine_rpm, throttle / gas_value, slip / slip_ratio, boost, gear,
## speed_kmh / fwd_speed...). Propriedade ausente nunca gera erro nem
## spam: o valor cai para um padrão e o efeito correspondente só fica
## mais simples. RPM aceita 0..1 normalizado, 0..9 (x1000) ou RPM real.
##
## Performance: _process sem alocações pesadas — sem dicionários, sem criar
## nós, sem strings novas; só leitura de propriedades já resolvidas,
## matemática escalar e atualização de pitch/volume/emissão. O fade das
## marcas roda a ~12 Hz sobre o pool fixo.

const SAMPLE_RATE := 22050
const ENGINE_BASE_FREQ := 80.0 ## Hz do loop do motor em pitch_scale 1.0.

## Volumes base (dB) de cada camada.
@export var engine_volume_db := -15.0
@export var tire_volume_db := -17.0
@export var blowoff_volume_db := -11.0
@export var crackle_volume_db := -13.0
@export var impact_volume_db := -8.0
## Slip mínimo (0..1) para fumaça e marcas aparecerem.
@export var slip_threshold := 0.28
## Velocidade mínima (km/h) para fumaça/marcas.
@export var skid_min_speed_kmh := 16.0
## Tamanho do pool de marcas de pneu (segmentos reutilizáveis).
@export var skid_pool_size := 256
## Tempo (s) até a marca sumir por completo.
@export var skid_lifetime := 14.0
## Largura da marca de pneu (m).
@export var skid_width := 0.24
## Offsets locais das rodas traseiras quando não há pivôs reais
## (frente do carro em -Z, origem perto do chão).
@export var rear_left_offset := Vector3(-0.82, 0.05, 1.35)
@export var rear_right_offset := Vector3(0.82, 0.05, 1.35)
## Altura das marcas acima da origem do carro (evita z-fighting).
@export var ground_offset_y := 0.02

var _physics: Node
var _source: Node3D ## Nó cuja transform representa o carro no mundo.
var _wheel_pivots: Array = []
var _active := false
var _built := false

var _engine_player: AudioStreamPlayer
var _tire_player: AudioStreamPlayer
var _blowoff_player: AudioStreamPlayer
var _crackle_player: AudioStreamPlayer
var _impact_player: AudioStreamPlayer

var _smoke: Array[GPUParticles3D] = []
var _skid_instance: MultiMeshInstance3D
var _skid_multimesh: MultiMesh
var _skid_age := PackedFloat32Array()
var _skid_cursor := 0
var _skid_fade_accumulator := 0.0
var _prev_wheel_ground: Array[Vector3] = [Vector3.ZERO, Vector3.ZERO]
var _has_prev_wheel: Array[bool] = [false, false]

# Telemetria resolvida no setup: nome da propriedade + fator de conversão.
var _rpm_name := &""
var _throttle_name := &""
var _brake_name := &""
var _speed_name := &""
var _speed_factor := 3.6
var _slip_name := &""
var _slip_is_angle := false
var _boost_name := &""
var _gear_name := &""
var _load_name := &""

# Estado suavizado (sem alocação por frame).
var _rpm_norm := 0.0
var _throttle := 0.0
var _throttle_raw := 0.0 # Sem suavização: é o que detecta "soltou o pé".
var _prev_throttle_raw := 0.0
var _slip := 0.0
var _boost := 0.0
var _speed_kmh := 0.0
var _gear := 0
var _prev_gear := 0
var _tire_volume_current := -60.0
var _blowoff_cooldown := 0.0
var _crackle_cooldown := 0.0
var _impact_cooldown := 0.0
var _brake_light_value := 0.0
var _variation_counter := 0


## Liga o VFX/áudio à física, resolve a telemetria, constrói sons,
## partículas e pool de marcas (uma vez) e já deixa ativo.
func setup(physics: Node) -> void:
	_physics = physics
	_resolve_telemetry()
	_resolve_source()
	_ensure_built()
	set_active(true)


## Liga/desliga tudo: desligado para os players, apaga a fumaça e desliga
## o _process (custo zero em menu/garagem). As marcas já no chão ficam.
func set_active(active: bool) -> void:
	_active = active
	if active:
		_ensure_built()
		_resolve_source()
		_has_prev_wheel[0] = false
		_has_prev_wheel[1] = false
		set_process(true)
		if _engine_player != null and not _engine_player.playing and is_inside_tree():
			_engine_player.play()
	else:
		set_process(false)
		for player in [_engine_player, _tire_player, _blowoff_player,
				_crackle_player, _impact_player]:
			if player != null:
				player.stop()
		for emitter in _smoke:
			emitter.emitting = false


func is_active() -> bool:
	return _active


## Avisa uma troca de marcha manual. Se a física já expõe `gear`, a troca
## também é detectada sozinha; o cooldown interno evita estalo duplicado
## quando os dois caminhos disparam juntos.
func notify_shift() -> void:
	if not _built or _crackle_cooldown > 0.0:
		return
	_crackle_cooldown = 0.18
	_play_crackle(0.7 + _rpm_norm * 0.6)


## Avisa uma batida. `strength` em 0..1 (valores maiores são tratados como
## velocidade de impacto em km/h e normalizados).
func notify_impact(strength: float) -> void:
	_ensure_built()
	if _impact_cooldown > 0.0:
		return
	_impact_cooldown = 0.12
	var normalized := strength if strength <= 1.0 else strength / 40.0
	normalized = clampf(normalized, 0.05, 1.0)
	_impact_player.volume_db = impact_volume_db - (1.0 - normalized) * 14.0
	_impact_player.pitch_scale = 0.85 + normalized * 0.35
	_impact_player.stop()
	if is_inside_tree():
		_impact_player.play()


## Valor do freio (0..1) para quem quiser sincronizar a lanterna com o
## áudio/VFX. Guardado aqui; a aplicação visual fica com o main/garagem,
## que são donos dos materiais da lanterna.
func set_brake_light_value(value: float) -> void:
	_brake_light_value = clampf(value, 0.0, 1.0)


func get_brake_light_value() -> float:
	return _brake_light_value


## Pivôs reais das rodas (opcional, melhora fumaça/marcas). Aceita 4 pivôs
## [FL, FR, RL, RR] ou só os 2 traseiros.
func set_wheel_pivots(pivots: Array) -> void:
	_wheel_pivots = pivots
	_has_prev_wheel[0] = false
	_has_prev_wheel[1] = false


## Nó que representa o carro no mundo (opcional; por padrão é detectado da
## física ou do pai deste nó).
func set_source_node(node: Node3D) -> void:
	_source = node
	_has_prev_wheel[0] = false
	_has_prev_wheel[1] = false


func _process(delta: float) -> void:
	if not _active or not _built:
		return
	var dt := clampf(delta, 0.0, 0.05)
	_blowoff_cooldown = maxf(_blowoff_cooldown - dt, 0.0)
	_crackle_cooldown = maxf(_crackle_cooldown - dt, 0.0)
	_impact_cooldown = maxf(_impact_cooldown - dt, 0.0)

	_read_telemetry(dt)
	_update_engine_audio(dt)
	_update_tire_audio(dt)
	_detect_blowoff_and_shifts()
	_update_smoke_and_skids(dt)

	_prev_throttle_raw = _throttle_raw
	_prev_gear = _gear


# --- Telemetria -------------------------------------------------------------

func _resolve_telemetry() -> void:
	_rpm_name = _first_property([&"rpm", &"engine_rpm", &"current_rpm", &"rpm_value"])
	_throttle_name = _first_property([&"throttle", &"throttle_value",
			&"input_throttle", &"gas_value", &"gas", &"accelerator",
			&"throttle_input"])
	_brake_name = _first_property([&"brake_value", &"brake", &"brake_input"])
	_speed_name = _first_property([&"speed_kmh", &"kmh", &"speed_mph",
			&"fwd_speed", &"forward_speed", &"speed"])
	if _speed_name == &"speed_kmh" or _speed_name == &"kmh":
		_speed_factor = 1.0
	elif _speed_name == &"speed_mph":
		_speed_factor = 1.609
	else:
		_speed_factor = 3.6 # m/s -> km/h.
	_slip_name = _first_property([&"max_tire_slip", &"slip", &"slip_ratio",
			&"rear_slip", &"lateral_slip", &"drift_amount",
			&"slip_angle_deg", &"slip_angle", &"drift_angle"])
	_slip_is_angle = str(_slip_name).contains("angle")
	_boost_name = _first_property([&"boost", &"turbo_boost", &"boost_pressure",
			&"turbo_pressure", &"boost_bar"])
	_gear_name = _first_property([&"gear", &"current_gear"])
	_load_name = _first_property([&"engine_load", &"load"])


func _first_property(candidates: Array) -> StringName:
	if _physics == null:
		return &""
	for candidate in candidates:
		var property_name := candidate as StringName
		if property_name in _physics:
			return property_name
	return &""


func _read_float(property_name: StringName, fallback: float) -> float:
	if _physics == null or property_name == &"":
		return fallback
	var value: Variant = _physics.get(property_name)
	if value is float or value is int:
		return float(value)
	if value is bool:
		return 1.0 if value else 0.0
	return fallback


func _read_telemetry(dt: float) -> void:
	var fast := 1.0 - exp(-12.0 * dt)
	var medium := 1.0 - exp(-8.0 * dt)

	var raw_rpm := _read_float(_rpm_name, 0.0)
	var target_rpm := 0.0
	if raw_rpm > 20.0:
		target_rpm = clampf((raw_rpm - 900.0) / 6600.0, 0.0, 1.0)
	elif raw_rpm > 1.5:
		target_rpm = clampf((raw_rpm * 1000.0 - 900.0) / 6600.0, 0.0, 1.0)
	elif raw_rpm > 0.0:
		target_rpm = clampf(raw_rpm, 0.0, 1.0)
	_rpm_norm = lerpf(_rpm_norm, target_rpm, fast)

	var raw_throttle := _read_float(_throttle_name, 0.0)
	if raw_throttle > 1.5:
		raw_throttle /= 100.0
	_throttle_raw = clampf(raw_throttle, 0.0, 1.0)
	_throttle = lerpf(_throttle, _throttle_raw, fast)

	var raw_slip := absf(_read_float(_slip_name, 0.0))
	if _slip_is_angle:
		raw_slip /= 35.0
	elif raw_slip > 1.5:
		raw_slip /= 100.0
	_slip = lerpf(_slip, clampf(raw_slip, 0.0, 1.0), medium)

	var raw_boost := _read_float(_boost_name, 0.0)
	if raw_boost > 1.6:
		raw_boost /= 1.6
	_boost = lerpf(_boost, clampf(raw_boost, 0.0, 1.0), medium)

	_speed_kmh = absf(_read_float(_speed_name, 0.0)) * _speed_factor
	_gear = int(_read_float(_gear_name, float(_gear)))
	# Sem telemetria de freio, mantém o valor vindo de set_brake_light_value.
	if _brake_name != &"":
		var raw_brake := _read_float(_brake_name, 0.0)
		if raw_brake > 1.5:
			raw_brake /= 100.0
		_brake_light_value = clampf(raw_brake, 0.0, 1.0)


func _resolve_source() -> void:
	if _wheel_pivots.is_empty() and _physics != null and &"wheel_pivots" in _physics:
		var pivots_value: Variant = _physics.get(&"wheel_pivots")
		if pivots_value is Array:
			_wheel_pivots = pivots_value
	if _source != null and _source != self:
		return # Fonte definida explicitamente com set_source_node().
	if _physics is Node3D:
		_source = _physics as Node3D
		return
	if _physics != null and &"car" in _physics:
		var car_value: Variant = _physics.get(&"car")
		if car_value is Node3D:
			_source = car_value as Node3D
			return
	var parent := get_parent()
	_source = parent as Node3D if parent is Node3D else self


# --- Áudio em tempo real ----------------------------------------------------

func _engine_load() -> float:
	if _load_name != &"":
		return clampf(_read_float(_load_name, _throttle), 0.0, 1.0)
	return _throttle


func _update_engine_audio(_dt: float) -> void:
	if _engine_player == null:
		return
	if not _engine_player.playing and is_inside_tree():
		_engine_player.play()
	var load_value := _engine_load()
	_engine_player.pitch_scale = lerpf(0.55, 2.35, _rpm_norm) * (1.0 + load_value * 0.04)
	# Marcha lenta discreta; sobe com RPM e carga (pé no fundo = mais alto).
	_engine_player.volume_db = engine_volume_db - 7.0 \
			+ _rpm_norm * 5.0 + load_value * 6.0


func _slip_factor() -> float:
	var by_slip := smoothstep(slip_threshold, 1.0, _slip)
	var by_speed := smoothstep(skid_min_speed_kmh, skid_min_speed_kmh + 35.0, _speed_kmh)
	return by_slip * by_speed


func _update_tire_audio(dt: float) -> void:
	if _tire_player == null:
		return
	var factor := _slip_factor()
	var target_volume := -60.0
	if factor > 0.02:
		target_volume = tire_volume_db - 10.0 + factor * 10.0
		if not _tire_player.playing and is_inside_tree():
			_tire_player.play()
	_tire_volume_current = lerpf(_tire_volume_current, target_volume,
			1.0 - exp(-10.0 * dt))
	_tire_player.volume_db = _tire_volume_current
	_tire_player.pitch_scale = 0.85 + factor * 0.45 \
			+ clampf(_speed_kmh / 220.0, 0.0, 1.0) * 0.2
	if factor <= 0.01 and _tire_volume_current < -55.0 and _tire_player.playing:
		_tire_player.stop()


func _detect_blowoff_and_shifts() -> void:
	# Blow-off: soltou o acelerador de repente com giro/boost altos.
	if _blowoff_cooldown <= 0.0 and _prev_throttle_raw > 0.65 and _throttle_raw < 0.25 \
			and _rpm_norm > 0.5 and (_boost > 0.22 or _boost_name == &""):
		_blowoff_cooldown = 0.45
		_variation_counter += 1
		_blowoff_player.volume_db = blowoff_volume_db \
				- (1.0 - maxf(_boost, _rpm_norm)) * 6.0
		_blowoff_player.pitch_scale = 0.94 + float(_variation_counter % 5) * 0.03
		_blowoff_player.stop()
		if is_inside_tree():
			_blowoff_player.play()
	# Troca de marcha detectada pela telemetria (redução estala mais).
	if _gear != _prev_gear and _prev_gear > 0 and _gear > 0 \
			and _crackle_cooldown <= 0.0:
		if _gear < _prev_gear and _rpm_norm > 0.4:
			_crackle_cooldown = 0.18
			_play_crackle(0.85 + _rpm_norm * 0.5)
		elif _gear > _prev_gear and _throttle > 0.55:
			_crackle_cooldown = 0.18
			_play_crackle(0.45)


func _play_crackle(intensity: float) -> void:
	if _crackle_player == null:
		return
	_variation_counter += 1
	_crackle_player.volume_db = crackle_volume_db \
			- (1.0 - clampf(intensity, 0.0, 1.0)) * 9.0
	_crackle_player.pitch_scale = 0.9 + float(_variation_counter % 7) * 0.035
	_crackle_player.stop()
	if is_inside_tree():
		_crackle_player.play()


# --- Fumaça e marcas de pneu ------------------------------------------------

func _rear_wheel_world_position(index: int) -> Vector3:
	# Pivôs reais têm prioridade: 4 pivôs -> índices 2/3; 2 pivôs -> 0/1.
	var pivot_index := -1
	if _wheel_pivots.size() >= 4:
		pivot_index = 2 + index
	elif _wheel_pivots.size() == 2:
		pivot_index = index
	if pivot_index >= 0:
		var pivot := _wheel_pivots[pivot_index] as Node3D
		if pivot != null and pivot.is_inside_tree():
			return pivot.global_position
	var offset := rear_left_offset if index == 0 else rear_right_offset
	if _source != null and _source.is_inside_tree():
		return _source.global_transform * offset
	return global_transform * offset if is_inside_tree() else offset


func _update_smoke_and_skids(dt: float) -> void:
	var factor := _slip_factor()
	var smoking := factor > 0.03
	var car_yaw := 0.0
	if _source != null and _source.is_inside_tree():
		car_yaw = _source.global_rotation.y
	var ground_base_y := 0.055
	if _source != null and _source.is_inside_tree():
		# Origem do carro fica ~0,12 m acima do asfalto com a suspensao
		# assentada; a marca vai no asfalto, nao flutuando na altura da origem.
		ground_base_y = _source.global_position.y - 0.065 + ground_offset_y

	for index in 2:
		var wheel_pos := _rear_wheel_world_position(index)
		if index < _smoke.size() and is_inside_tree():
			var emitter := _smoke[index]
			emitter.global_position = wheel_pos + Vector3(0.0, 0.12, 0.0)
			emitter.global_rotation = Vector3(0.0, car_yaw, 0.0)
			emitter.emitting = smoking
			if smoking:
				emitter.amount_ratio = clampf(0.25 + factor * 0.75, 0.0, 1.0)
		# Marca no chão: y preso à base do carro para não flutuar com a roda.
		var ground_pos := Vector3(wheel_pos.x, ground_base_y, wheel_pos.z)
		if not _has_prev_wheel[index]:
			_prev_wheel_ground[index] = ground_pos
			_has_prev_wheel[index] = true
			continue
		var previous := _prev_wheel_ground[index]
		var distance := previous.distance_to(ground_pos)
		if distance > 3.0:
			# Teleporte/respawn: não desenha uma linha atravessando a cidade.
			_prev_wheel_ground[index] = ground_pos
		elif smoking and _slip > slip_threshold and _speed_kmh > skid_min_speed_kmh:
			if distance >= 0.32:
				_place_skid_segment(previous, ground_pos)
				_prev_wheel_ground[index] = ground_pos
			# Sem distância suficiente, mantém o ponto anterior para o
			# segmento acumular comprimento entre frames.
		else:
			_prev_wheel_ground[index] = ground_pos
	_update_skid_fade(dt)


func _place_skid_segment(from_pos: Vector3, to_pos: Vector3) -> void:
	if _skid_multimesh == null or skid_pool_size <= 0:
		return
	var middle := (from_pos + to_pos) * 0.5
	var direction := to_pos - from_pos
	var segment_length := maxf(direction.length(), 0.05)
	var yaw := atan2(direction.x, direction.z)
	# Quad deitado no chão (normal para cima), alinhado à direção do trecho.
	var basis := Basis(Vector3.UP, yaw) * Basis(Vector3.RIGHT, -PI * 0.5) \
			* Basis.from_scale(Vector3(skid_width, segment_length + 0.04, 1.0))
	var slot := _skid_cursor
	_skid_cursor = (_skid_cursor + 1) % skid_pool_size
	_skid_multimesh.set_instance_transform(slot, Transform3D(basis, middle))
	_skid_multimesh.set_instance_color(slot, Color(0.02, 0.02, 0.02, 0.55))
	_skid_age[slot] = 0.0


func _update_skid_fade(dt: float) -> void:
	if _skid_multimesh == null:
		return
	_skid_fade_accumulator += dt
	if _skid_fade_accumulator < 0.08:
		return
	var elapsed := _skid_fade_accumulator
	_skid_fade_accumulator = 0.0
	for slot in skid_pool_size:
		var age := _skid_age[slot]
		if age >= skid_lifetime:
			continue
		age += elapsed
		_skid_age[slot] = age
		var alpha := 0.55 * clampf(1.0 - age / skid_lifetime, 0.0, 1.0)
		_skid_multimesh.set_instance_color(slot, Color(0.02, 0.02, 0.02, alpha))


# --- Construção (uma vez) ---------------------------------------------------

func _ensure_built() -> void:
	if _built:
		return
	_built = true
	_engine_player = _make_player("Motor", _make_engine_stream(), engine_volume_db)
	_tire_player = _make_player("Pneu", _make_tire_stream(), -60.0)
	_blowoff_player = _make_player("BlowOff", _make_blowoff_stream(), blowoff_volume_db)
	_crackle_player = _make_player("Estalos", _make_crackle_stream(), crackle_volume_db)
	_impact_player = _make_player("Batida", _make_impact_stream(), impact_volume_db)
	_build_smoke()
	_build_skid_pool()


func _make_player(player_name: String, stream: AudioStreamWAV,
		volume_db: float) -> AudioStreamPlayer:
	var player := AudioStreamPlayer.new()
	player.name = player_name
	player.stream = stream
	player.volume_db = volume_db
	add_child(player)
	return player


func _build_smoke() -> void:
	var gradient := Gradient.new()
	gradient.offsets = PackedFloat32Array([0.0, 0.25, 1.0])
	gradient.colors = PackedColorArray([
		Color(0.85, 0.85, 0.88, 0.0),
		Color(0.82, 0.82, 0.86, 0.34),
		Color(0.75, 0.75, 0.8, 0.0),
	])
	var ramp := GradientTexture1D.new()
	ramp.gradient = gradient
	ramp.width = 64

	var quad_material := StandardMaterial3D.new()
	quad_material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	quad_material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	quad_material.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
	quad_material.vertex_color_use_as_albedo = true
	quad_material.albedo_color = Color.WHITE
	quad_material.depth_draw_mode = BaseMaterial3D.DEPTH_DRAW_DISABLED
	var quad := QuadMesh.new()
	quad.size = Vector2(0.62, 0.62)
	quad.material = quad_material

	for index in 2:
		var process := ParticleProcessMaterial.new()
		process.direction = Vector3(0.0, 0.75, 1.0).normalized() # Sobe e vai p/ trás.
		process.spread = 22.0
		process.gravity = Vector3(0.0, 1.1, 0.0)
		process.initial_velocity_min = 1.1
		process.initial_velocity_max = 2.6
		process.damping_min = 1.2
		process.damping_max = 2.0
		process.scale_min = 0.5
		process.scale_max = 1.5
		process.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_SPHERE
		process.emission_sphere_radius = 0.16
		process.color_ramp = ramp
		var emitter := GPUParticles3D.new()
		emitter.name = "FumacaTraseira%d" % index
		emitter.amount = 30
		emitter.lifetime = 0.95
		emitter.randomness = 0.55
		emitter.local_coords = false # Partícula fica no mundo, não gruda no carro.
		emitter.emitting = false
		emitter.process_material = process
		emitter.draw_pass_1 = quad
		emitter.visibility_aabb = AABB(Vector3(-24.0, -6.0, -24.0), Vector3(48.0, 18.0, 48.0))
		emitter.top_level = true
		add_child(emitter)
		_smoke.append(emitter)


func _build_skid_pool() -> void:
	skid_pool_size = maxi(skid_pool_size, 16)
	_skid_age.resize(skid_pool_size)
	for slot in skid_pool_size:
		_skid_age[slot] = skid_lifetime # Começa tudo invisível/expirado.

	var material := StandardMaterial3D.new()
	material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	material.vertex_color_use_as_albedo = true
	material.albedo_color = Color(0.02, 0.02, 0.02, 0.0)
	material.cull_mode = BaseMaterial3D.CULL_DISABLED
	material.render_priority = 1
	var quad := QuadMesh.new()
	quad.size = Vector2.ONE
	quad.material = material

	_skid_multimesh = MultiMesh.new()
	_skid_multimesh.transform_format = MultiMesh.TRANSFORM_3D
	_skid_multimesh.use_colors = true
	_skid_multimesh.mesh = quad
	_skid_multimesh.instance_count = skid_pool_size
	var hidden := Transform3D(Basis.from_scale(Vector3.ZERO), Vector3(0.0, -50.0, 0.0))
	for slot in skid_pool_size:
		_skid_multimesh.set_instance_transform(slot, hidden)
		_skid_multimesh.set_instance_color(slot, Color(0.0, 0.0, 0.0, 0.0))

	_skid_instance = MultiMeshInstance3D.new()
	_skid_instance.name = "MarcasDePneu"
	_skid_instance.multimesh = _skid_multimesh
	_skid_instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_skid_instance.custom_aabb = AABB(Vector3(-600.0, -20.0, -600.0), Vector3(1200.0, 40.0, 1200.0))
	_skid_instance.top_level = true # Marcas são do mundo, não acompanham o carro.
	add_child(_skid_instance)


# --- Síntese de áudio (WAV PCM gerado em código) ----------------------------

func _make_wav(samples: PackedFloat32Array, loop: bool) -> AudioStreamWAV:
	var data := PackedByteArray()
	data.resize(samples.size() * 2)
	for i in samples.size():
		data.encode_s16(i * 2, int(clampf(samples[i], -1.0, 1.0) * 32767.0))
	var stream := AudioStreamWAV.new()
	stream.format = AudioStreamWAV.FORMAT_16_BITS
	stream.mix_rate = SAMPLE_RATE
	stream.stereo = false
	stream.data = data
	if loop:
		stream.loop_mode = AudioStreamWAV.LOOP_FORWARD
		stream.loop_begin = 0
		stream.loop_end = samples.size()
	return stream


## Loop do motor: harmônicos de 80 Hz com modulação de escape a 40 Hz.
## Todas as frequências completam ciclos inteiros em 0,5 s, então o loop
## emenda sem clique; o pitch_scale faz o papel da rotação.
func _make_engine_stream() -> AudioStreamWAV:
	var count := SAMPLE_RATE / 2
	var samples := PackedFloat32Array()
	samples.resize(count)
	for i in count:
		var t := float(i) / float(SAMPLE_RATE)
		var pulse := 0.82 + 0.18 * sin(TAU * 40.0 * t)
		var value := 0.52 * sin(TAU * ENGINE_BASE_FREQ * t)
		value += 0.30 * sin(TAU * ENGINE_BASE_FREQ * 2.0 * t + 0.4)
		value += 0.17 * sin(TAU * ENGINE_BASE_FREQ * 3.0 * t + 0.9)
		value += 0.10 * sin(TAU * ENGINE_BASE_FREQ * 0.5 * t)
		value += 0.06 * sin(TAU * ENGINE_BASE_FREQ * 5.0 * t + 1.7)
		samples[i] = value * pulse * 0.82
	return _make_wav(samples, true)


## Loop do pneu: ruído filtrado (chiado) com crossfade nas pontas para
## emendar sem clique. Semente fixa = mesmo som em todo aparelho.
func _make_tire_stream() -> AudioStreamWAV:
	var count := SAMPLE_RATE
	var samples := PackedFloat32Array()
	samples.resize(count)
	var rng := RandomNumberGenerator.new()
	rng.seed = 90210
	var filtered := 0.0
	var previous := 0.0
	for i in count:
		var noise := rng.randf_range(-1.0, 1.0)
		filtered = lerpf(filtered, noise, 0.32) # Passa-baixa simples.
		var hiss := filtered - previous * 0.55 # Realça o chiado.
		previous = filtered
		samples[i] = hiss * 0.85
	var fade := 2048
	for i in fade:
		var weight := float(i) / float(fade)
		samples[count - fade + i] = lerpf(samples[count - fade + i], samples[i], weight)
	return _make_wav(samples, true)


## Blow-off: sopro de ar comprimido — ruído passa-alta com envelope que
## cai rápido e leve varredura de frequência para baixo.
func _make_blowoff_stream() -> AudioStreamWAV:
	var count := int(SAMPLE_RATE * 0.5)
	var samples := PackedFloat32Array()
	samples.resize(count)
	var rng := RandomNumberGenerator.new()
	rng.seed = 4242
	var previous_noise := 0.0
	var phase := 0.0
	for i in count:
		var t := float(i) / float(SAMPLE_RATE)
		var progress := float(i) / float(count)
		var noise := rng.randf_range(-1.0, 1.0)
		var high := noise - previous_noise
		previous_noise = noise
		var freq := lerpf(2600.0, 750.0, progress)
		phase += TAU * freq / float(SAMPLE_RATE)
		var whistle := sin(phase) * 0.16
		var envelope := exp(-5.5 * t) * clampf(t / 0.012, 0.0, 1.0)
		samples[i] = (high * 0.62 + whistle) * envelope
	return _make_wav(samples, false)


## Estalos de escape: estouros curtos de ruído + grave, em sequência
## irregular, como redução de marcha com escape aberto.
func _make_crackle_stream() -> AudioStreamWAV:
	var count := int(SAMPLE_RATE * 0.42)
	var samples := PackedFloat32Array()
	samples.resize(count)
	var rng := RandomNumberGenerator.new()
	rng.seed = 777
	var pop_times := [0.0, 0.065, 0.14, 0.23, 0.31]
	var pop_strengths := [1.0, 0.75, 0.9, 0.6, 0.45]
	for pop in pop_times.size():
		var start := int(pop_times[pop] * SAMPLE_RATE)
		var length := int(SAMPLE_RATE * 0.07)
		for j in length:
			var index := start + j
			if index >= count:
				break
			var t := float(j) / float(SAMPLE_RATE)
			var envelope := exp(-55.0 * t)
			var noise := rng.randf_range(-1.0, 1.0)
			var thump := sin(TAU * 95.0 * t) * 0.5
			samples[index] += (noise * 0.75 + thump) * envelope \
					* pop_strengths[pop] * 0.8
	return _make_wav(samples, false)


## Batida: grave de impacto + estouro de ruído filtrado.
func _make_impact_stream() -> AudioStreamWAV:
	var count := int(SAMPLE_RATE * 0.38)
	var samples := PackedFloat32Array()
	samples.resize(count)
	var rng := RandomNumberGenerator.new()
	rng.seed = 31337
	var filtered := 0.0
	for i in count:
		var t := float(i) / float(SAMPLE_RATE)
		var noise := rng.randf_range(-1.0, 1.0)
		filtered = lerpf(filtered, noise, 0.18)
		var body := sin(TAU * 54.0 * t) * exp(-11.0 * t)
		var crash := filtered * exp(-16.0 * t)
		samples[i] = (body * 0.85 + crash * 0.7) * clampf(t / 0.004, 0.0, 1.0)
	return _make_wav(samples, false)
