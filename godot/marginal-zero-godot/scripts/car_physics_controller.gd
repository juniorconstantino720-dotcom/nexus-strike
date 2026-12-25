class_name CarPhysicsController
extends RigidBody3D
## Controlador arcade-estável de carro para o Marginal Zero (Godot 4.8).
##
## Modelo: RigidBody3D + 4 RayCast3D de suspensão. Cada roda aplica mola/
## amortecedor, força longitudinal (motor/freio) e força lateral por slip
## angle, sempre limitadas pela carga normal (mu * N). Isso dá transferência
## de peso natural, drift controlável e estabilidade a 60 Hz sem precisar de
## VehicleBody3D.
##
## Convenções (padrão Godot): frente do carro = -Z, direita = +X, cima = +Y.
## Ordem das rodas em setup_wheels(): [FL, FR, RL, RR]
## (dianteira esquerda, dianteira direita, traseira esquerda, traseira direita).
## Pivôs visuais devem ser filhos do corpo visual (ou do próprio carro) com
## origem no centro da roda; o spinner gira no eixo X local.
##
## Sem alocações pesadas por frame: arrays paralelos pré-alocados de tamanho 4,
## nenhum Dictionary/Array novo dentro de _physics_process.

signal gear_changed(gear: int)
signal impact(strength: float)

enum Drivetrain { RWD, AWD, FWD }

# ------------------------------------------------------------------ exports
@export_group("Massa e corpo")
## Massa do carro em kg (aplicada em RigidBody3D.mass no _ready/tuning).
@export var car_mass: float = 1350.0
## Centro de massa rebaixado: principal defesa contra capotamento.
## Convenção: origem do carro no chão (centro entre as rodas), então o COM
## fica a ~28 cm do chão, bem abaixo do centro da carroceria.
@export var center_of_mass_offset: Vector3 = Vector3(0.0, 0.28, -0.05)
## Tamanho da caixa de colisão criada se não houver CollisionShape3D filho.
@export var body_size: Vector3 = Vector3(1.82, 0.58, 4.35)
@export var body_center_height: float = 0.48

@export_group("Rodas e suspensão")
@export var wheel_radius: float = 0.34
@export var wheelbase: float = 2.70
@export var track_width: float = 1.64
## Altura do ponto de ancoragem do raio de suspensão (origem do RayCast3D).
@export var suspension_anchor_height: float = 0.50
## Curso útil da suspensão em repouso (m).
@export var suspension_rest_length: float = 0.34
## Rigidez da mola por roda (N/m). ~ peso do carro / 4 / compressão alvo.
@export var spring_stiffness: float = 52000.0
@export var spring_damping: float = 4200.0
## Barra estabilizadora: força extra por diferença de compressão no eixo.
@export var anti_roll_stiffness: float = 14000.0
@export var wheel_collision_mask: int = 1

@export_group("Aderência e direção")
## Coeficiente de atrito base do pneu (mu). >1 = pneu esportivo/slick.
@export var tire_grip: float = 1.35
## Quanto da força lateral máxima o pneu entrega (drift x trilho).
@export var lateral_grip_factor: float = 0.92
@export var max_steer_deg_low_speed: float = 34.0
@export var max_steer_deg_high_speed: float = 7.0
## Velocidade (m/s) em que o esterço já está no mínimo.
@export var steer_falloff_speed: float = 30.0
@export var steer_response: float = 7.5
## Assistência de contra-esterço/estabilidade de guinada (0 = desligado).
@export var counter_steer_assist: float = 0.55
@export var camber_deg: float = -1.5

@export_group("Motor e câmbio")
@export var drivetrain: Drivetrain = Drivetrain.RWD
## Curva de torque do motor: X 0..1 = 1000..8500 rpm, Y = torque em Nm.
## Se ficar nula, uma curva padrão é criada no _ready.
@export var torque_curve: Curve
@export var idle_rpm: float = 1000.0
@export var redline_rpm: float = 8500.0
@export var final_drive: float = 3.70
@export var gear_ratios: Array[float] = [3.60, 2.40, 1.70, 1.30, 1.00, 0.80]
@export var reverse_ratio: float = 3.20
@export var drivetrain_efficiency: float = 0.88
## Fração do torque dianteiro no AWD (0.5 = 50/50).
@export var awd_front_bias: float = 0.42
## Diferencial limitado simplificado: 0 = aberto, 1 = totalmente blocado.
@export var lsd_lock_factor: float = 0.55

@export_group("Freio, nitro e aerodinâmica")
## Força máxima total de frenagem (N), repartida com viés dianteiro.
@export var brake_force: float = 26000.0
@export var front_brake_bias: float = 0.65
@export var handbrake_force: float = 6800.0
## Força extra do nitro (N) aplicada no centro de massa.
@export var nitro_force: float = 9500.0
@export var nitro_drain_rate: float = 0.34
@export var nitro_refill_rate: float = 0.06
@export var drag_coefficient: float = 0.42
@export var downforce_coefficient: float = 1.15
@export var rolling_resistance: float = 140.0

# ------------------------------------------------------------------- inputs
## Entradas públicas (também podem ser escritas direto pelo HUD/input).
var input_throttle: float = 0.0
var input_brake: float = 0.0
var input_steer: float = 0.0 ## -1 esquerda, +1 direita.
var input_handbrake: bool = false
var input_nitro: bool = false

# --------------------------------------------------------------- telemetria
var speed_kmh: float = 0.0
var forward_speed: float = 0.0 ## m/s, positivo para frente.
var lateral_speed: float = 0.0 ## m/s, positivo deslizando para a direita.
var rpm: float = 1000.0
var gear: int = 1 ## -1 ré, 0 neutro, 1..6 marchas.
var boost_pressure: float = 0.0 ## 0..~1.2 (nitro/turbo), p/ HUD e câmera.
var slip_angle_deg: float = 0.0 ## Slip angle do carro inteiro (drift).
var max_tire_slip: float = 0.0 ## Maior |tan(slip)| entre as rodas (0..~1+).
var grounded_wheels: int = 0
var throttle_value: float = 0.0 ## Entrada já suavizada/limitada.
var brake_value: float = 0.0
var steer_value: float = 0.0
var is_drifting: bool = false
var nitro_amount: float = 1.0 ## 0..1 para HUD.
var nitro_active: bool = false

# ------------------------------------------------------------- estado interno
const WHEEL_COUNT: int = 4
const GRAVITY: float = 9.81

var _drive_enabled: bool = true
var _manual_gearbox: bool = false
var _manual_override_timer: float = 0.0
var _shift_cooldown: float = 0.0
var _shift_cut_timer: float = 0.0
var _shift_cut_duration: float = 0.16
var _nitro_amount: float = 1.0
var _nitro_active: bool = false
var _impact_cooldown: float = 0.0
var _reverse_armed: bool = false ## Ré só no 2º toque: freia, solta, aperta de novo.
var _power_multiplier: float = 1.0
var _turbo_multiplier: float = 1.0
var _brake_multiplier: float = 1.0
var _grip_multiplier: float = 1.0
var _nitro_multiplier: float = 1.0
var _wheel_offset: float = 0.0
var _prev_world_velocity: Vector3 = Vector3.ZERO
var _body_lean: Vector2 = Vector2.ZERO ## x = pitch, y = roll (rad, suavizado).

# Arrays paralelos por roda (índices 0..3 = FL, FR, RL, RR).
var _rays: Array[RayCast3D] = []
var _wheel_local_pos: Array[Vector3] = []
var _is_front: Array[bool] = [true, true, false, false]
var _is_left: Array[bool] = [true, false, true, false]
var _grounded: Array[bool] = [false, false, false, false]
var _compression: Array[float] = [0.0, 0.0, 0.0, 0.0] ## 0..1 do curso.
var _prev_compression_len: Array[float] = [0.0, 0.0, 0.0, 0.0]
var _compression_len: Array[float] = [0.0, 0.0, 0.0, 0.0]
var _spring_force: Array[float] = [0.0, 0.0, 0.0, 0.0]
var _normal_load: Array[float] = [0.0, 0.0, 0.0, 0.0]
var _contact_point: Array[Vector3] = [Vector3.ZERO, Vector3.ZERO, Vector3.ZERO, Vector3.ZERO]
var _contact_normal: Array[Vector3] = [Vector3.UP, Vector3.UP, Vector3.UP, Vector3.UP]
var _wheel_long_speed: Array[float] = [0.0, 0.0, 0.0, 0.0]
var _wheel_lat_speed: Array[float] = [0.0, 0.0, 0.0, 0.0]
var _wheel_slip: Array[float] = [0.0, 0.0, 0.0, 0.0]

# Visuais (opcionais; física funciona sem eles).
var _pivots: Array[Node3D] = [null, null, null, null]
var _spinners: Array[Node3D] = [null, null, null, null]
var _pivot_base_pos: Array[Vector3] = [Vector3.ZERO, Vector3.ZERO, Vector3.ZERO, Vector3.ZERO]
var _spin_angle: Array[float] = [0.0, 0.0, 0.0, 0.0]
var _visual_body: Node3D = null
var _visual_body_base_rotation: Vector3 = Vector3.ZERO


# ====================================================================== API
func set_inputs(throttle: float, brake: float, steer: float, handbrake: bool, nitro: bool) -> void:
	input_throttle = clampf(_finite(throttle, 0.0), 0.0, 1.0)
	input_brake = clampf(_finite(brake, 0.0), 0.0, 1.0)
	input_steer = clampf(_finite(steer, 0.0), -1.0, 1.0)
	input_handbrake = handbrake
	input_nitro = nitro


func set_drive_enabled(enabled: bool) -> void:
	_drive_enabled = enabled
	if not enabled:
		set_inputs(0.0, 0.0, 0.0, false, false)


func refill_nitro() -> void:
	_nitro_amount = 1.0
	nitro_amount = 1.0

func set_manual_gearbox(manual: bool) -> void:
	_manual_gearbox = manual
	_manual_override_timer = 0.0


func shift_up() -> void:
	# Troca manual funciona também no automático como override temporário.
	_manual_override_timer = 5.0
	if gear < gear_ratios.size():
		_set_gear(gear + 1 if gear >= 1 else 1)


func shift_down() -> void:
	_manual_override_timer = 5.0
	if gear > 1:
		_set_gear(gear - 1)
	elif gear == 1 and _manual_gearbox:
		_set_gear(0)
	elif gear == 0 and forward_speed < 0.5:
		_set_gear(-1)


## Reposiciona o carro zerando velocidades/inputs. Chamar fora do flush de
## física (ou via call_deferred) para não brigar com o solver.
func reset_car(xform: Transform3D) -> void:
	global_transform = xform
	linear_velocity = Vector3.ZERO
	angular_velocity = Vector3.ZERO
	set_inputs(0.0, 0.0, 0.0, false, false)
	throttle_value = 0.0
	brake_value = 0.0
	steer_value = 0.0
	rpm = idle_rpm
	_reverse_armed = false
	_shift_cut_timer = 0.0
	_manual_override_timer = 0.0
	_body_lean = Vector2.ZERO
	_prev_world_velocity = Vector3.ZERO
	_set_gear(1)
	sleeping = false
	reset_physics_interpolation()


## Liga os visuais das rodas. pivots/spinners na ordem [FL, FR, RL, RR];
## itens podem ser null. O pivô esterça (Y) e recebe cambagem (Z) e o
## deslocamento vertical da suspensão; o spinner gira no eixo X.
func setup_wheels(pivots: Array, spinners: Array) -> void:
	for i: int in WHEEL_COUNT:
		_pivots[i] = pivots[i] as Node3D if i < pivots.size() else null
		_spinners[i] = spinners[i] as Node3D if i < spinners.size() else null
		if _pivots[i] != null:
			_pivot_base_pos[i] = _pivots[i].position


## Corpo visual (GLB) que inclina com aceleração/curva. Deve ser filho do
## carro; a rotação base dele é preservada e só somamos pitch/roll pequenos.
func set_visual_body(node: Node3D) -> void:
	_visual_body = node
	if _visual_body != null:
		_visual_body_base_rotation = _visual_body.rotation


## Tuning por dicionário (loja/garagem). Níveis são números (0..5 típico);
## os demais valores são diretos nas unidades dos exports.
func apply_tuning(values: Dictionary) -> void:
	for key: Variant in values.keys():
		var value: float = _finite(float(values[key]), 0.0)
		match String(key):
			"engine_level":
				_power_multiplier = 1.0 + 0.12 * clampf(value, 0.0, 10.0)
			"turbo_level":
				_turbo_multiplier = 1.0 + 0.15 * clampf(value, 0.0, 10.0)
			"transmission_level":
				_shift_cut_duration = clampf(0.16 - 0.022 * value, 0.05, 0.16)
			"brake_level":
				_brake_multiplier = 1.0 + 0.14 * clampf(value, 0.0, 10.0)
			"weight_level":
				car_mass = 1350.0 * (1.0 - 0.04 * clampf(value, 0.0, 10.0))
				mass = car_mass
			"tire_level":
				_grip_multiplier = 1.0 + 0.08 * clampf(value, 0.0, 10.0)
			"nitro_level":
				_nitro_multiplier = 1.0 + 0.18 * clampf(value, 0.0, 10.0)
			"ride_height":
				suspension_rest_length = clampf(value, 0.18, 0.55)
				_update_ray_lengths()
			"spring_stiffness":
				spring_stiffness = clampf(value, 8000.0, 160000.0)
			"grip":
				tire_grip = clampf(value, 0.4, 2.5)
			"camber":
				camber_deg = clampf(value, -6.0, 2.0)
			"wheel_offset":
				_wheel_offset = clampf(value, -0.10, 0.20)
				_layout_wheels()
			"final_drive":
				final_drive = clampf(value, 2.2, 5.5)
			"drivetrain":
				drivetrain = clampi(int(value), 0, 2) as Drivetrain


# ==================================================================== setup
func _ready() -> void:
	mass = car_mass
	center_of_mass_mode = RigidBody3D.CENTER_OF_MASS_MODE_CUSTOM
	center_of_mass = center_of_mass_offset
	linear_damp = 0.04
	angular_damp = 0.25
	can_sleep = false
	contact_monitor = true
	max_contacts_reported = 8
	# CCD por raio (1 = cast ray): evita atravessar parede em alta velocidade.
	continuous_cd = 1
	var material := PhysicsMaterial.new()
	material.friction = 0.12 # Corpo desliza na parede; quem segura é o pneu.
	material.bounce = 0.05
	physics_material_override = material

	if torque_curve == null:
		torque_curve = _make_default_torque_curve()

	_ensure_collision_shape()
	_create_wheel_rays()
	_layout_wheels()
	rpm = idle_rpm
	gear = 1
	_reverse_armed = false


func _make_default_torque_curve() -> Curve:
	# X: 0 = 1000 rpm, 1 = 8500 rpm. Y: torque em Nm (motor esportivo 2.0T).
	var curve := Curve.new()
	curve.min_value = 0.0
	curve.max_value = 520.0
	curve.add_point(Vector2(0.00, 190.0))
	curve.add_point(Vector2(0.18, 330.0))
	curve.add_point(Vector2(0.38, 420.0))
	curve.add_point(Vector2(0.58, 445.0))
	curve.add_point(Vector2(0.78, 425.0))
	curve.add_point(Vector2(0.92, 385.0))
	curve.add_point(Vector2(1.00, 340.0))
	return curve


func _ensure_collision_shape() -> void:
	for child: Node in get_children():
		if child is CollisionShape3D:
			return # Respeita colisão autorada na cena.
	var shape_node := CollisionShape3D.new()
	var box := BoxShape3D.new()
	box.size = body_size
	shape_node.shape = box
	shape_node.position = Vector3(0.0, body_center_height, 0.0)
	add_child(shape_node)


func _create_wheel_rays() -> void:
	_rays.clear()
	_wheel_local_pos.clear()
	for i: int in WHEEL_COUNT:
		var ray := RayCast3D.new()
		ray.enabled = true
		ray.collision_mask = wheel_collision_mask
		ray.collide_with_areas = false
		ray.collide_with_bodies = true
		ray.hit_from_inside = false
		add_child(ray)
		_rays.append(ray)
		_wheel_local_pos.append(Vector3.ZERO)


func _layout_wheels() -> void:
	var half_track: float = track_width * 0.5 + _wheel_offset
	var half_base: float = wheelbase * 0.5
	for i: int in WHEEL_COUNT:
		var x: float = -half_track if _is_left[i] else half_track
		var z: float = -half_base if _is_front[i] else half_base
		_wheel_local_pos[i] = Vector3(x, suspension_anchor_height, z)
		if i < _rays.size():
			_rays[i].position = _wheel_local_pos[i]
	_update_ray_lengths()


func _update_ray_lengths() -> void:
	var length: float = suspension_rest_length + wheel_radius
	for ray: RayCast3D in _rays:
		ray.target_position = Vector3(0.0, -length, 0.0)


# ================================================================== física
func _physics_process(delta: float) -> void:
	if delta <= 0.0:
		return
	# Guarda anti-NaN: se algo externo corromper a velocidade, zera e segue.
	if not (is_finite(linear_velocity.x) and is_finite(linear_velocity.y) and is_finite(linear_velocity.z)):
		linear_velocity = Vector3.ZERO
	if not (is_finite(angular_velocity.x) and is_finite(angular_velocity.y) and is_finite(angular_velocity.z)):
		angular_velocity = Vector3.ZERO

	_shift_cooldown = maxf(_shift_cooldown - delta, 0.0)
	_shift_cut_timer = maxf(_shift_cut_timer - delta, 0.0)
	_manual_override_timer = maxf(_manual_override_timer - delta, 0.0)
	_impact_cooldown = maxf(_impact_cooldown - delta, 0.0)

	_update_smoothed_inputs(delta)
	_update_telemetry_base()
	_update_gearbox(delta)
	_update_engine(delta)

	var basis: Basis = global_transform.basis.orthonormalized()
	var up: Vector3 = basis.y
	var steer_angle: float = _current_steer_angle()

	# --- Passo 1: suspensão e leitura de cada roda -------------------------
	grounded_wheels = 0
	max_tire_slip = 0.0
	for i: int in WHEEL_COUNT:
		_sample_wheel(i, basis, steer_angle, delta)
		if _grounded[i]:
			grounded_wheels += 1
			max_tire_slip = maxf(max_tire_slip, absf(_wheel_slip[i]))
	for i: int in WHEEL_COUNT:
		if _grounded[i]:
			_apply_suspension(i)

	# --- Passo 2: forças de pneu (longitudinal + lateral) ------------------
	var drive_force_total: float = _engine_drive_force()
	var drive_weight_sum: float = 0.0
	for i: int in WHEEL_COUNT:
		if _grounded[i] and _is_driven(i):
			drive_weight_sum += _drive_weight(i)

	for i: int in WHEEL_COUNT:
		if _grounded[i]:
			_apply_tire_forces(i, basis, steer_angle, drive_force_total, drive_weight_sum)

	_apply_aero_and_stability(basis, up, delta)
	_update_visuals(delta)
	_update_telemetry_final()


func _update_smoothed_inputs(delta: float) -> void:
	var throttle_target: float = input_throttle if _drive_enabled else 0.0
	var brake_target: float = input_brake if _drive_enabled else 0.0
	var steer_target: float = input_steer if _drive_enabled else 0.0
	# Acelerador sobe rápido e cai mais rápido; freio é quase imediato.
	throttle_value = move_toward(throttle_value, throttle_target, delta * (4.5 if throttle_target > throttle_value else 9.0))
	brake_value = move_toward(brake_value, brake_target, delta * 10.0)
	# Direção suavizada, com retorno ao centro mais rápido que o esterço.
	var steer_rate: float = steer_response * (1.6 if absf(steer_target) < absf(steer_value) else 1.0)
	# Em alta velocidade o esterço entra mais devagar (sem tranco na reta);
	# o retorno ao centro continua rápido em qualquer velocidade.
	if absf(steer_target) >= absf(steer_value):
		steer_rate *= lerpf(1.0, 0.6, clampf(absf(forward_speed) / 30.0, 0.0, 1.0))
	steer_value = move_toward(steer_value, steer_target, delta * steer_rate)


func _update_telemetry_base() -> void:
	var local_vel: Vector3 = global_transform.basis.orthonormalized().transposed() * linear_velocity
	forward_speed = -local_vel.z
	lateral_speed = local_vel.x
	speed_kmh = linear_velocity.length() * 3.6
	slip_angle_deg = rad_to_deg(atan2(lateral_speed, absf(forward_speed) + 1.5))


func _update_telemetry_final() -> void:
	is_drifting = grounded_wheels >= 2 and speed_kmh > 18.0 and absf(slip_angle_deg) > 12.0


func _current_steer_angle() -> float:
	# Esterço máximo cai com a velocidade (estabilidade em reta).
	var speed_factor: float = clampf(absf(forward_speed) / maxf(steer_falloff_speed, 1.0), 0.0, 1.0)
	# Queda não-linear: já reduz bastante o esterço em velocidade média.
	var max_deg: float = lerpf(max_steer_deg_low_speed, max_steer_deg_high_speed,
		pow(speed_factor, 0.7))
	# Input +1 = direita; em Godot girar para a direita é rotação Y negativa.
	var angle: float = -steer_value * deg_to_rad(max_deg)
	# Contra-esterço assistido: se a traseira está escapando (guinada alta),
	# soma um pouco de esterço contrário ao giro. Sinal: guinada p/ direita
	# (angular_velocity.y < 0) pede esterço p/ esquerda (ângulo Y positivo).
	if counter_steer_assist > 0.0 and absf(forward_speed) > 6.0:
		var drift_factor: float = clampf(absf(slip_angle_deg) / 30.0, 0.0, 1.0)
		angle += clampf(-angular_velocity.y * 0.10, -0.14, 0.14) * counter_steer_assist * drift_factor
	return angle


func _sample_wheel(i: int, basis: Basis, steer_angle: float, delta: float) -> void:
	var ray: RayCast3D = _rays[i]
	ray.force_raycast_update()
	_grounded[i] = ray.is_colliding()
	_normal_load[i] = 0.0
	if not _grounded[i]:
		_compression[i] = 0.0
		_compression_len[i] = 0.0
		_prev_compression_len[i] = 0.0
		_wheel_slip[i] = 0.0
		return

	_contact_point[i] = ray.get_collision_point()
	_contact_normal[i] = ray.get_collision_normal().normalized()
	var origin: Vector3 = ray.global_position
	var distance: float = origin.distance_to(_contact_point[i])
	# Compressão em metros: quanto a mola foi espremida além do repouso.
	var compression_len: float = clampf(
		suspension_rest_length - (distance - wheel_radius), 0.0, suspension_rest_length + 0.12)
	_compression[i] = clampf(compression_len / maxf(suspension_rest_length, 0.01), 0.0, 1.25)
	# Limita o pico do amortecedor no primeiro contato apos voo/queda.
	var compression_speed: float = clampf(
		(compression_len - _prev_compression_len[i]) / delta, -2.5, 2.5)
	_prev_compression_len[i] = compression_len

	_compression_len[i] = compression_len
	# Mola + amortecedor (a barra estabilizadora entra depois, com o par já
	# amostrado, em _apply_suspension).
	_spring_force[i] = spring_stiffness * compression_len \
		+ spring_damping * compression_speed

	# Velocidade do ponto de contato, decomposta no referencial da roda.
	var point_vel: Vector3 = linear_velocity \
		+ angular_velocity.cross(_contact_point[i] - global_position)
	var local_vel: Vector3 = basis.transposed() * point_vel
	var wheel_steer: float = steer_angle if _is_front[i] else 0.0
	var wheel_fwd: Vector3 = Vector3(-sin(wheel_steer), 0.0, -cos(wheel_steer))
	var wheel_right: Vector3 = Vector3(cos(wheel_steer), 0.0, -sin(wheel_steer))
	_wheel_long_speed[i] = local_vel.dot(wheel_fwd)
	_wheel_lat_speed[i] = local_vel.dot(wheel_right)
	_wheel_slip[i] = _wheel_lat_speed[i] / (absf(_wheel_long_speed[i]) + 2.0)


func _apply_suspension(i: int) -> void:
	# Barra estabilizadora: transfere carga entre as rodas do mesmo eixo,
	# segurando a carroceria na curva sem endurecer a suspensão em reta.
	var pair: int = i + 1 if _is_left[i] else i - 1
	var anti_roll: float = 0.0
	if _grounded[pair]:
		anti_roll = anti_roll_stiffness * (_compression_len[i] - _compression_len[pair])
	# Limite físico: nunca empurrar mais que ~2.2x o peso por roda.
	var max_force: float = car_mass * GRAVITY * 2.2
	var spring_force: float = clampf(_spring_force[i] + anti_roll, 0.0, max_force)
	_normal_load[i] = spring_force
	apply_force(_contact_normal[i] * spring_force, _contact_point[i] - global_position)


func _is_driven(i: int) -> bool:
	match drivetrain:
		Drivetrain.RWD:
			return not _is_front[i]
		Drivetrain.FWD:
			return _is_front[i]
		_:
			return true


func _drive_weight(i: int) -> float:
	# LSD simplificado: roda com mais carga recebe mais torque, mas o fator
	# de blocagem mistura com repartição igual para a roda leve não patinar
	# sozinha nem o carro puxar de lado.
	var load_share: float = sqrt(maxf(_normal_load[i], 1.0))
	var equal_share: float = sqrt(car_mass * GRAVITY * 0.25)
	var weight: float = lerpf(load_share, equal_share, lsd_lock_factor)
	if drivetrain == Drivetrain.AWD:
		weight *= awd_front_bias if _is_front[i] else (1.0 - awd_front_bias)
	return weight


func _apply_tire_forces(i: int, basis: Basis, steer_angle: float,
		drive_force_total: float, drive_weight_sum: float) -> void:
	var normal: Vector3 = _contact_normal[i]
	var load: float = _normal_load[i]
	var mu: float = tire_grip * _grip_multiplier
	var max_tire_force: float = mu * load

	var wheel_steer: float = steer_angle if _is_front[i] else 0.0
	var fwd_global: Vector3 = basis * Vector3(-sin(wheel_steer), 0.0, -cos(wheel_steer))
	var right_global: Vector3 = basis * Vector3(cos(wheel_steer), 0.0, -sin(wheel_steer))
	# Projeta no plano do chão para funcionar em rampas.
	fwd_global = (fwd_global - normal * fwd_global.dot(normal)).normalized()
	right_global = (right_global - normal * right_global.dot(normal)).normalized()

	# --- Longitudinal: motor, freio e freio de mão -------------------------
	var long_force: float = 0.0
	if _is_driven(i) and drive_weight_sum > 0.001 and absf(drive_force_total) > 0.01:
		long_force += drive_force_total * (_drive_weight(i) / drive_weight_sum)

	var braking_input: float = brake_value if gear >= 0 else throttle_value
	if not _drive_enabled:
		braking_input = 1.0 # Estacionado: segura o carro parado.
	if braking_input > 0.01:
		var axle_share: float = front_brake_bias if _is_front[i] else (1.0 - front_brake_bias)
		var wheel_brake: float = brake_force * _brake_multiplier * braking_input * axle_share * 0.5
		# Freio sempre contra o movimento da roda, com zona morta p/ não tremer.
		long_force -= clampf(_wheel_long_speed[i] * car_mass * 2.2, -wheel_brake, wheel_brake)

	if input_handbrake and _drive_enabled and not _is_front[i]:
		long_force -= clampf(_wheel_long_speed[i] * car_mass * 3.0,
			-handbrake_force * 0.5, handbrake_force * 0.5)

	# --- Lateral: slip angle com saturação suave (tanh) --------------------
	var lat_factor: float = lateral_grip_factor
	if input_handbrake and _drive_enabled and not _is_front[i]:
		lat_factor *= 0.22 # Traseira solta = drift de freio de mão.
	var slip_angle: float = atan2(_wheel_lat_speed[i], absf(_wheel_long_speed[i]) + 1.5)
	var lat_force: float = -tanh(slip_angle * 7.0) * max_tire_force * lat_factor
	# Amortecimento lateral em baixa velocidade: mata o deslizamento parado.
	if absf(forward_speed) < 3.0:
		lat_force -= clampf(_wheel_lat_speed[i] * load * 0.55, -max_tire_force, max_tire_force)

	# Círculo de atrito: longitudinal + lateral juntos não passam de mu*N.
	var combined: Vector2 = Vector2(long_force, lat_force)
	var combined_len: float = combined.length()
	var limit: float = max_tire_force * 1.08
	if combined_len > limit and combined_len > 0.001:
		combined *= limit / combined_len

	var force: Vector3 = fwd_global * combined.x + right_global * combined.y
	if is_finite(force.x) and is_finite(force.y) and is_finite(force.z):
		apply_force(force, _contact_point[i] - global_position)


func _apply_aero_and_stability(basis: Basis, up: Vector3, delta: float) -> void:
	var speed: float = linear_velocity.length()
	if speed > 0.5:
		# Arrasto quadrático + resistência ao rolamento.
		apply_central_force(-linear_velocity.normalized()
			* (drag_coefficient * speed * speed + rolling_resistance))
		# Downforce mantém o carro plantado em alta velocidade.
		apply_central_force(-up * downforce_coefficient * forward_speed * absf(forward_speed))

	# Nitro: força central para frente enquanto houver carga.
	if _nitro_active:
		apply_central_force(-basis.z * nitro_force * _nitro_multiplier)

	# Estabilidade de guinada: torque que aproxima a taxa de giro da desejada
	# pelo esterço. É o que segura o drift sem girar 360 nem endireitar seco.
	if grounded_wheels >= 2 and absf(forward_speed) > 2.5:
		var steer_angle: float = _current_steer_angle()
		# Guinada desejada limitada pela aderência lateral disponível:
		# em alta velocidade o carro não pode girar rápido sem rodar.
		var max_yaw_rate: float = tire_grip * GRAVITY / maxf(absf(forward_speed), 5.0) * 1.15
		var desired_yaw_rate: float = clampf(
			forward_speed / maxf(wheelbase, 0.5) * tan(steer_angle),
			-max_yaw_rate, max_yaw_rate)
		var yaw_error: float = desired_yaw_rate - angular_velocity.y
		var assist: float = clampf(yaw_error * car_mass * 1.35, -9000.0, 9000.0)
		apply_torque(Vector3.UP * assist * (0.35 + 0.65 * counter_steer_assist))

	# Amortecimento de pitch/roll no referencial do carro (anti-capotamento).
	var local_ang: Vector3 = basis.transposed() * angular_velocity
	var damp_local: Vector3 = Vector3(-local_ang.x * car_mass * 0.55, 0.0,
		-local_ang.z * car_mass * 0.75)
	apply_torque(basis * damp_local)

	# Lean visual a partir da aceleração real (mundo -> referencial do carro).
	# Acelerando, o nariz levanta; freando, mergulha; em curva, a carroceria
	# rola para fora.
	var world_accel: Vector3 = (linear_velocity - _prev_world_velocity) / maxf(delta, 0.001)
	_prev_world_velocity = linear_velocity
	var accel: Vector3 = basis.transposed() * world_accel
	var target_pitch: float = clampf(-accel.z * 0.0035, -0.045, 0.045)
	var target_roll: float = clampf(accel.x * 0.0045, -0.06, 0.06)
	var lean_rate: float = 1.0 - exp(-7.0 * delta)
	_body_lean.x = lerpf(_body_lean.x, target_pitch, lean_rate)
	_body_lean.y = lerpf(_body_lean.y, target_roll, lean_rate)


# ============================================================ motor/câmbio
func _update_gearbox(delta: float) -> void:
	# Ré estilo jogo de rua: o 1º toque no freio PARA o carro; soltar e
	# apertar de novo (2º toque) engata a ré. Segurar o freio não engata.
	var stopped: bool = absf(forward_speed) < 0.35
	if gear >= 1:
		if forward_speed > 1.0:
			_reverse_armed = false
		elif stopped and brake_value < 0.08 and throttle_value < 0.05:
			_reverse_armed = true # parado e pedal solto: próximo toque = ré
		if _reverse_armed and stopped and brake_value > 0.25 and throttle_value < 0.05:
			_reverse_armed = false
			_set_gear(-1)
			return
	# Acelerador parado sai da ré (1º toque para, 2º sai andando).
	if gear == -1 and throttle_value > 0.25 and forward_speed > -0.35:
		_reverse_armed = false
		_set_gear(1)
		return
	if gear <= 0 or _shift_cooldown > 0.0:
		return
	if _manual_gearbox or _manual_override_timer > 0.0:
		return
	# Automático: sobe perto do corte, desce quando o motor "morre".
	if rpm > redline_rpm - 550.0 and gear < gear_ratios.size() and throttle_value > 0.15:
		_set_gear(gear + 1)
	elif rpm < 2700.0 and gear > 1 and forward_speed > 1.0:
		_set_gear(gear - 1)


func _set_gear(new_gear: int) -> void:
	new_gear = clampi(new_gear, -1, gear_ratios.size())
	if new_gear == gear:
		return
	gear = new_gear
	_shift_cooldown = 0.38
	_shift_cut_timer = _shift_cut_duration # Corte de torque na troca.
	gear_changed.emit(gear)


func _current_ratio() -> float:
	if gear == -1:
		return reverse_ratio
	if gear >= 1 and gear <= gear_ratios.size():
		return gear_ratios[gear - 1]
	return 0.0


func _update_engine(delta: float) -> void:
	# RPM a partir da velocidade da roda; em baixa velocidade a embreagem
	# "patina" e o acelerador levanta o giro (saída de semáforo/launch).
	var ratio: float = _current_ratio()
	var wheel_rpm: float = absf(forward_speed) / maxf(wheel_radius, 0.05) \
		* ratio * final_drive * 60.0 / TAU
	var clutch_factor: float = clampf(absf(forward_speed) / 7.0, 0.0, 1.0)
	var flare_rpm: float = idle_rpm + throttle_value * 3200.0 * (1.0 - clutch_factor)
	var target_rpm: float = clampf(maxf(wheel_rpm, flare_rpm), idle_rpm, redline_rpm)
	if gear == 0:
		target_rpm = idle_rpm + throttle_value * (redline_rpm - idle_rpm) * 0.92
	# Corte de giro: bate no limitador e volta.
	if target_rpm >= redline_rpm - 60.0 and throttle_value > 0.6:
		target_rpm = redline_rpm - 420.0
	rpm = lerpf(rpm, target_rpm, 1.0 - exp(-9.0 * delta))

	# Nitro: consome com acelerador, recarrega devagar e mais rápido no drift.
	_nitro_active = _drive_enabled and input_nitro and throttle_value > 0.35 \
		and gear >= 1 and _nitro_amount > 0.01 and grounded_wheels >= 2
	if _nitro_active:
		_nitro_amount = maxf(_nitro_amount - nitro_drain_rate * delta, 0.0)
	else:
		var refill: float = nitro_refill_rate * (2.6 if is_drifting else 1.0)
		_nitro_amount = minf(_nitro_amount + refill * delta, 1.0)
	nitro_amount = _nitro_amount
	nitro_active = _nitro_active
	var boost_target: float = 0.0
	if _nitro_active:
		boost_target = 1.15
	elif throttle_value > 0.5 and _turbo_multiplier > 1.01:
		# Teto 1.15: sem ele o turbo nivel 5 passava de 2.7 e o HUD lia
		# como porcentagem, mostrando a barra de boost quase vazia.
		boost_target = clampf(0.55 * (_turbo_multiplier - 1.0) / 0.15, 0.0, 1.15)
	boost_pressure = lerpf(boost_pressure, boost_target, 1.0 - exp(-6.0 * delta))


func _engine_drive_force() -> float:
	if not _drive_enabled or gear == 0 or _shift_cut_timer > 0.0:
		return 0.0
	if input_handbrake:
		return 0.0 # Freio de mão corta o torque: traseira trava e desliza.
	# Na ré quem acelera é o pedal de freio; nas marchas, o acelerador.
	var pedal: float = throttle_value if gear >= 1 else brake_value
	if gear == -1:
		# Ré limitada a ~40 km/h, com corte suave perto do limite.
		if forward_speed < -8.0:
			pedal *= clampf(1.0 - (-forward_speed - 8.0) / 3.0, 0.0, 1.0)
	if pedal < 0.01:
		# Freio motor leve ao soltar o acelerador em marcha.
		if gear >= 1 and forward_speed > 3.0:
			return -car_mass * 0.55 * _current_ratio()
		return 0.0
	var curve_x: float = clampf((rpm - 1000.0) / 7500.0, 0.0, 1.0)
	var torque_nm: float = torque_curve.sample(curve_x) \
		* _power_multiplier * _turbo_multiplier
	var wheel_torque: float = torque_nm * _current_ratio() * final_drive \
		* drivetrain_efficiency
	var force: float = wheel_torque / maxf(wheel_radius, 0.05) * pedal
	return clampf(force, -car_mass * GRAVITY * 1.6, car_mass * GRAVITY * 1.6) \
		if gear >= 1 else -absf(force)


# ================================================================== visuais
func _update_visuals(delta: float) -> void:
	var steer_angle: float = _current_steer_angle()
	var camber_rad: float = deg_to_rad(camber_deg)
	for i: int in WHEEL_COUNT:
		# Giro da roda: velocidade longitudinal da roda, ou do carro se no ar.
		var spin_speed: float = _wheel_long_speed[i] if _grounded[i] else forward_speed
		if input_handbrake and not _is_front[i] and _grounded[i]:
			spin_speed = 0.0 # Roda traseira travada no freio de mão.
		_spin_angle[i] = wrapf(_spin_angle[i] - spin_speed / maxf(wheel_radius, 0.05) * delta,
			-TAU, TAU)
		if _pivots[i] != null:
			var pivot: Node3D = _pivots[i]
			# Altura do cubo no referencial do carro: ancoragem - curso livre
			# + compressão atual. No ar (compressão 0) a roda "pendura".
			var hub_y: float = suspension_anchor_height - suspension_rest_length \
				+ _compression_len[i]
			pivot.position = Vector3(_pivot_base_pos[i].x, hub_y, _pivot_base_pos[i].z)
			var wheel_steer: float = steer_angle if _is_front[i] else 0.0
			var camber: float = camber_rad if _is_left[i] else -camber_rad
			pivot.rotation = Vector3(0.0, wheel_steer, camber)
		if _spinners[i] != null:
			_spinners[i].rotation.x = _spin_angle[i]
	if _visual_body != null:
		_visual_body.rotation = _visual_body_base_rotation \
			+ Vector3(_body_lean.x, 0.0, _body_lean.y)


# ================================================================== impacto
func _integrate_forces(state: PhysicsDirectBodyState3D) -> void:
	if _impact_cooldown > 0.0:
		return
	var strongest: float = 0.0
	for i: int in state.get_contact_count():
		strongest = maxf(strongest, state.get_contact_impulse(i).length())
	# Impulso de contato normal (chão) fica bem abaixo disso; batida passa.
	var threshold: float = car_mass * 1.1
	if strongest > threshold:
		_impact_cooldown = 0.25
		impact.emit(clampf(strongest / (car_mass * 6.0), 0.0, 1.0))


func _finite(value: float, fallback: float) -> float:
	return value if is_finite(value) else fallback
