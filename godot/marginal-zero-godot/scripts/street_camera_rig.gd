class_name StreetCameraRig
extends Camera3D
## Câmera de perseguição estilo jogo de corrida de rua (Marginal Zero).
##
## Três vistas: externa (perseguição com atraso angular no drift), capô e
## para-choque. Lê a telemetria do alvo por duck-typing (speed_kmh,
## boost_pressure, slip_angle_deg, is_drifting, sinal impact) sem depender
## da classe concreta do carro; se não houver telemetria, usa a velocidade
## do RigidBody3D. Quando inativa, não toca em nada (não briga com outra
## câmera nem com o lobby).

enum View { CHASE, HOOD, BUMPER }

@export_group("Vista externa")
@export var chase_distance: float = 8.4
@export var chase_height: float = 3.1
## Ponto olhado acima da origem do carro.
@export var look_height: float = 1.05
## Quanto olha à frente do carro (m), somado a um termo por velocidade.
@export var look_ahead: float = 2.2
## Rapidez com que a câmera acompanha a guinada do carro (rad/s aprox.).
@export var yaw_follow_rate: float = 4.2
## No drift a câmera demora mais para virar: é o atraso que mostra o carro
## de lado em vez de colar atrás dele.
@export var drift_yaw_follow_rate: float = 1.7
@export var position_follow_rate: float = 9.0
## 0 = câmera segue a frente do carro; 1 = segue a direção da velocidade.
@export var velocity_heading_blend: float = 0.45

@export_group("Vistas internas")
## Posições no referencial do carro (frente = -Z).
@export var hood_offset: Vector3 = Vector3(0.0, 1.08, -1.55)
@export var bumper_offset: Vector3 = Vector3(0.0, 0.45, -2.42)

@export_group("FOV e shake")
@export var base_fov: float = 68.0
@export var max_fov: float = 84.0
## Velocidade (km/h) em que o FOV chega no máximo.
@export var fov_full_speed_kmh: float = 210.0
@export var nitro_fov_boost: float = 6.0
@export var shake_decay: float = 3.2
@export var shake_strength: float = 0.055

const VIEW_NAMES: Array[String] = ["externa", "capô", "para-choque"]

var _target: Node3D = null
var _active: bool = false
var _view: View = View.CHASE
var _chase_yaw: float = 0.0
var _shake: float = 0.0
var _shake_time: float = 0.0
var _snapped: bool = false

## Nome da vista atual: "externa", "capô" ou "para-choque".
var view_name: String:
	get:
		return VIEW_NAMES[int(_view)]


func _ready() -> void:
	near = 0.08
	far = 720.0 # cidade inteira + colinas; alem disso so custa fill-rate
	fov = base_fov
	# Quem liga a câmera é set_active(); até lá ela não disputa o `current`.
	current = false
	if _target != null and is_instance_valid(_target):
		snap_to_target() # setup() pode ter sido chamado antes de entrar na árvore.


## Define o alvo (normalmente o CarPhysicsController) e encaixa a câmera.
func setup(target: Node3D) -> void:
	if _target != null and is_instance_valid(_target) \
			and _target.has_signal("impact") \
			and _target.is_connected("impact", _on_target_impact):
		_target.disconnect("impact", _on_target_impact)
	_target = target
	if _target != null and _target.has_signal("impact") \
			and not _target.is_connected("impact", _on_target_impact):
		_target.connect("impact", _on_target_impact)
	snap_to_target()


## Liga/desliga a câmera. Desligada, ela não se move nem rouba o `current`.
func set_active(active: bool) -> void:
	_active = active
	current = active
	if active and not _snapped:
		snap_to_target()


## Volta para a vista externa atras do carro (entrar em partida).
func reset_view() -> void:
	_view = View.CHASE
	_snapped = false
	snap_to_target()


## Alterna externa -> capô -> para-choque -> externa. Retorna o nome novo.
func cycle_view() -> String:
	_view = ((int(_view) + 1) % VIEW_NAMES.size()) as View
	snap_to_target()
	return view_name


## Adiciona tremor (0..1). Impactos do carro chamam isso automaticamente.
func add_shake(amount: float) -> void:
	if is_finite(amount):
		_shake = clampf(_shake + amount, 0.0, 1.0)


## Teleporta a câmera para a posição ideal da vista atual (respawn/troca).
func snap_to_target() -> void:
	if _target == null or not is_instance_valid(_target):
		return
	if not is_inside_tree() or not _target.is_inside_tree():
		_snapped = false # Encaixa no _ready/set_active, sem erro de transform.
		return
	_chase_yaw = _target.global_rotation.y
	_shake = 0.0
	h_offset = 0.0
	v_offset = 0.0
	fov = base_fov
	_place_camera(0.0, true)
	_snapped = true


func _physics_process(delta: float) -> void:
	if not _active or _target == null or not is_instance_valid(_target):
		return
	_shake_time += delta
	_update_shake(delta)
	_place_camera(delta, false)
	_update_fov(delta)
	_apply_shake_offset()


func _place_camera(delta: float, snap: bool) -> void:
	match _view:
		View.CHASE:
			_place_chase(delta, snap)
		View.HOOD:
			_place_fixed(hood_offset)
		View.BUMPER:
			_place_fixed(bumper_offset)


func _place_chase(delta: float, snap: bool) -> void:
	var target_pos: Vector3 = _target.global_position
	var desired_yaw: float = _desired_chase_yaw()
	if snap:
		_chase_yaw = desired_yaw
	else:
		# Atraso angular: no drift a câmera vira devagar e o carro aparece
		# de lado; em reta ela cola atrás rápido.
		var drifting: bool = _read_bool("is_drifting", false)
		var rate: float = drift_yaw_follow_rate if drifting else yaw_follow_rate
		_chase_yaw = lerp_angle(_chase_yaw, desired_yaw, 1.0 - exp(-rate * delta))

	var behind: Vector3 = Basis(Vector3.UP, _chase_yaw) \
		* Vector3(0.0, chase_height, chase_distance)
	var desired_pos: Vector3 = target_pos + behind
	# Avanço pela velocidade compensa o atraso da suavização em alta
	# velocidade, para a câmera não ficar longe demais do carro.
	if _target is RigidBody3D:
		var vel: Vector3 = (_target as RigidBody3D).linear_velocity
		vel.y = 0.0
		desired_pos += vel * 0.10
	# Anti-clip: se um predio/parede estiver entre o carro e a posicao
	# desejada, a camera para antes da parede em vez de entrar nela.
	desired_pos = _avoid_wall_clip(target_pos + Vector3.UP * 1.1, desired_pos)
	if snap:
		global_position = desired_pos
	else:
		var blend: float = 1.0 - exp(-position_follow_rate * delta)
		global_position = global_position.lerp(desired_pos, blend)
		# Se o carro teleportou (reset), não arrasta a câmera pela cidade.
		if global_position.distance_squared_to(desired_pos) > 900.0:
			global_position = desired_pos

	var speed_kmh: float = _read_speed_kmh()
	var forward: Vector3 = -_target.global_transform.basis.z
	var look_point: Vector3 = target_pos + Vector3.UP * look_height \
		+ forward * (look_ahead + speed_kmh * 0.012)
	_look_at_safe(look_point)


## Raio carro -> camera desejada (so mundo estatico, camada 1). Se bater,
## devolve o ponto a 0,35 m antes da parede, sem colar dentro do carro.
func _avoid_wall_clip(from_pos: Vector3, desired_pos: Vector3) -> Vector3:
	if not is_inside_tree():
		return desired_pos
	var query := PhysicsRayQueryParameters3D.create(from_pos, desired_pos, 1)
	if _target is CollisionObject3D:
		query.exclude = [(_target as CollisionObject3D).get_rid()]
	var hit: Dictionary = get_world_3d().direct_space_state.intersect_ray(query)
	if hit.is_empty():
		return desired_pos
	var hit_pos: Vector3 = hit["position"]
	var segment: Vector3 = desired_pos - from_pos
	var total: float = segment.length()
	if total < 0.01:
		return desired_pos
	var hit_dist: float = from_pos.distance_to(hit_pos)
	var safe_dist: float = clampf(hit_dist - 0.35, total * 0.18, total)
	return from_pos + segment / total * safe_dist


func _place_fixed(offset: Vector3) -> void:
	# Capô/para-choque: colado no carro, olhando para onde ele aponta.
	global_position = _target.to_global(offset)
	var forward: Vector3 = -_target.global_transform.basis.z
	var up: Vector3 = _target.global_transform.basis.y
	_look_at_safe(global_position + forward * 12.0 + up * 0.35)


func _desired_chase_yaw() -> float:
	var car_yaw: float = _target.global_rotation.y
	# Mistura a frente do carro com a direção real do movimento: no drift
	# isso evita a câmera girar junto e esconder o ângulo do carro.
	if _target is RigidBody3D:
		var vel: Vector3 = (_target as RigidBody3D).linear_velocity
		vel.y = 0.0
		if vel.length_squared() > 25.0:
			var velocity_yaw: float = atan2(-vel.x, -vel.z)
			var slip: float = absf(_read_float("slip_angle_deg", 0.0))
			var blend: float = velocity_heading_blend \
				* clampf(slip / 35.0, 0.25, 1.0)
			return lerp_angle(car_yaw, velocity_yaw, blend)
	return car_yaw


func _look_at_safe(point: Vector3) -> void:
	if global_position.distance_squared_to(point) < 0.0001:
		return
	var up: Vector3 = Vector3.UP
	# Evita singularidade do look_at olhando reto para cima/baixo.
	var direction: Vector3 = (point - global_position).normalized()
	if absf(direction.dot(up)) > 0.98:
		up = -_target.global_transform.basis.z
	look_at(point, up)


func _update_fov(delta: float) -> void:
	var speed_kmh: float = _read_speed_kmh()
	var speed_factor: float = clampf(speed_kmh / maxf(fov_full_speed_kmh, 1.0), 0.0, 1.0)
	# Curva suave: FOV abre mais no fim, sensação de velocidade sem enjoo.
	var target_fov: float = lerpf(base_fov, max_fov, speed_factor * speed_factor)
	target_fov += clampf(_read_float("boost_pressure", 0.0), 0.0, 1.2) * nitro_fov_boost
	if _view != View.CHASE:
		target_fov += 4.0 # Capô/para-choque um pouco mais abertos.
	fov = lerpf(fov, target_fov, 1.0 - exp(-3.5 * delta))


func _update_shake(delta: float) -> void:
	# Guinada muito alta (giro/drift extremo) treme um pouco sozinha.
	if _target is RigidBody3D:
		var yaw_rate: float = absf((_target as RigidBody3D).angular_velocity.y)
		if yaw_rate > 1.25:
			_shake = maxf(_shake, clampf((yaw_rate - 1.25) * 0.16, 0.0, 0.35))
	_shake = maxf(_shake - shake_decay * delta * (0.35 + _shake), 0.0)


func _apply_shake_offset() -> void:
	if _shake <= 0.001:
		h_offset = 0.0
		v_offset = 0.0
		return
	# Tremor por senoides em frequências diferentes (sem random por frame,
	# sem alocação): usa h/v_offset da câmera, não briga com a posição.
	var amp: float = _shake * _shake * shake_strength
	h_offset = sin(_shake_time * 47.0) * amp + sin(_shake_time * 31.0 + 1.7) * amp * 0.6
	v_offset = sin(_shake_time * 59.0 + 0.6) * amp + sin(_shake_time * 41.0) * amp * 0.6


func _on_target_impact(strength: float) -> void:
	add_shake(clampf(strength, 0.0, 1.0) * 0.85)


# ------------------------------------------------- leitura de telemetria
func _read_float(property: StringName, fallback: float) -> float:
	var value: Variant = _target.get(property)
	if value == null:
		return fallback
	var number: float = float(value)
	return number if is_finite(number) else fallback


func _read_bool(property: StringName, fallback: bool) -> bool:
	var value: Variant = _target.get(property)
	return bool(value) if value != null else fallback


func _read_speed_kmh() -> float:
	var telemetry: float = _read_float("speed_kmh", -1.0)
	if telemetry >= 0.0:
		return telemetry
	if _target is RigidBody3D:
		return (_target as RigidBody3D).linear_velocity.length() * 3.6
	return 0.0
