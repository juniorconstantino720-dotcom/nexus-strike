extends Node
class_name CarTuningGarage

## Tuning, visual e câmera de garagem do Marginal Zero (Godot 4.8, mobile).
##
## Integração esperada (feita pelo main, este script não cria UI):
## 1. Criar o nó, adicionar à árvore e chamar setup(...) uma vez.
## 2. UI chama upgrade()/set_slider_value()/cycle_*()/toggle_*() e save_setup()
##    ao soltar um slider (upgrade/cycle/toggle já salvam sozinhos).
## 3. Na garagem: set_garage_camera_active(true) e, a cada frame,
##    update_garage_camera(delta, posicao_global_do_carro).
##    Fora da garagem: set_garage_camera_active(false) — o input é desligado
##    e update_garage_camera() vira no-op, então nada é capturado na corrida.
##
## Convenções assumidas do carro (ajustáveis pelos exports abaixo):
## - Frente do carro apontando para -Z, origem perto do chão, centro em X=0.
## - wheel_pivots na ordem [dianteira esq., dianteira dir., traseira esq.,
##   traseira dir.]; o giro da roda fica num filho do pivô (o pivô só recebe
##   offset lateral, cambagem em Z e escala do estilo de roda).
## - physics é o nó de física do carro e pode expor apply_tuning(Dictionary).
##   Sem esse método, o tuning fica só visual (nada quebra).
##
## Performance: nenhum trabalho pesado por frame. Coleta de materiais,
## duplicação e construção do body kit acontecem uma vez no setup();
## apply_all() só roda quando algo muda. A câmera usa apenas matemática
## escalar, sem alocações.

signal upgrade_applied(kind: String, level: int)
signal slider_changed(key: String, value: float)
signal paint_changed(color: Color, index: int)
signal bodykit_changed(index: int)
signal wheel_style_changed(index: int)
signal lights_toggled(on: bool)
signal neon_toggled(on: bool)
signal focus_changed(index: int)
signal setup_saved
signal setup_loaded

const SAVE_PATH := "user://car_setup.json"
const SAVE_VERSION := 1
const MAX_LEVEL := 5

const UPGRADE_KINDS := ["engine", "turbo", "transmission", "brake", "weight", "tire", "nitro"]
# Apelidos em pt-BR aceitos pela UI.
const UPGRADE_ALIASES := {
	"motor": "engine",
	"cambio": "transmission",
	"câmbio": "transmission",
	"freio": "brake",
	"freios": "brake",
	"peso": "weight",
	"pneu": "tire",
	"pneus": "tire",
	"roda": "tire",
	"rodas": "tire",
}
const DRIVETRAINS := ["RWD", "FWD", "AWD"]

# Sliders: chave -> Vector2(mínimo, máximo). Unidades no comentário de cada var.
const SLIDER_RANGES := {
	"ride_height": Vector2(-0.06, 0.10),
	"spring_stiffness": Vector2(0.5, 2.0),
	"camber": Vector2(-5.0, 1.0),
	"grip": Vector2(0.7, 1.4),
	"wheel_offset": Vector2(0.0, 0.06),
	"final_drive": Vector2(0.8, 1.3),
}

# Pinturas. O índice 0 é branco = sem tingimento (visual aprovado intacto).
# A cor multiplica a textura existente (albedo_color), então detalhes da
# textura (painéis, sujeira, faixas) continuam visíveis.
const PAINT_NAMES := [
	"Original", "Azul Meia-Noite", "Vermelho Marginal", "Verde Neon",
	"Roxo Sunset", "Laranja Drift", "Preto Fosco", "Prata Espelho",
	"Amarelo Táxi LA", "Rosa Sakura",
]
const PAINT_COLORS := [
	Color(1.0, 1.0, 1.0),
	Color(0.25, 0.45, 1.0),
	Color(1.0, 0.16, 0.14),
	Color(0.25, 1.0, 0.45),
	Color(0.62, 0.3, 1.0),
	Color(1.0, 0.5, 0.12),
	Color(0.08, 0.08, 0.09),
	Color(0.85, 0.88, 0.92),
	Color(1.0, 0.82, 0.15),
	Color(1.0, 0.55, 0.75),
]
# Vector3(metallic, roughness, clearcoat) por pintura.
const PAINT_FINISHES := [
	Vector3(0.35, 0.35, 0.6),
	Vector3(0.75, 0.28, 0.9),
	Vector3(0.7, 0.3, 0.9),
	Vector3(0.65, 0.32, 0.8),
	Vector3(0.8, 0.25, 1.0),
	Vector3(0.7, 0.3, 0.9),
	Vector3(0.2, 0.72, 0.1),
	Vector3(1.0, 0.16, 0.7),
	Vector3(0.55, 0.34, 0.8),
	Vector3(0.6, 0.3, 0.9),
]

const BODYKIT_COUNT := 4 # 0 nenhum, 1 street, 2 drift, 3 track.
const WHEEL_STYLE_COUNT := 4
# Estilo de roda: cor multiplicadora do material + escala segura do pivô.
const WHEEL_STYLE_COLORS := [
	Color(1.0, 1.0, 1.0),
	Color(0.16, 0.16, 0.18),
	Color(0.85, 0.58, 0.3),
	Color(1.15, 1.15, 1.18),
]
const WHEEL_STYLE_SCALES := [1.0, 1.02, 0.98, 1.04]
const WHEEL_STYLE_FINISHES := [
	Vector2(0.6, 0.35), Vector2(0.85, 0.3), Vector2(0.9, 0.28), Vector2(0.4, 0.45),
]

# Nomes de malha/material que nunca recebem pintura (vidro, pneu, luz etc.).
const PAINT_EXCLUDED_WORDS := [
	"glass", "window", "vidro", "tire", "tyre", "pneu", "wheel", "rim", "roda",
	"light", "lamp", "farol", "lanterna", "interior", "seat", "banco",
	"plastic", "plastico", "black", "preto", "trim", "chrome", "cromado",
	"mirror", "espelho", "grille", "grade", "exhaust", "escape",
]

## Deslocamento do personagem em relação ao centro do carro (foco da câmera).
@export var character_offset := Vector3(1.7, 0.0, 0.5)
## Distâncias inicial/mínima/máxima da câmera de garagem (metros).
@export var garage_distance := 6.8
@export var garage_min_distance := 3.0
@export var garage_max_distance := 11.0
## Massa base do carro (kg) antes da redução de peso.
@export var base_mass_kg := 1350.0

# --- Estado do tuning (persistido em JSON) ---------------------------------
var engine_level := 0
var turbo_level := 0
var transmission_level := 0
var brake_level := 0
var weight_level := 0
var tire_level := 0
var nitro_level := 0

var ride_height := 0.0 ## Deslocamento vertical visual (m), -0.06..0.10.
var spring_stiffness := 1.0 ## Rigidez da suspensão (multiplicador).
var camber := -1.0 ## Cambagem (graus); negativo = topo da roda para dentro.
var grip := 1.0 ## Aderência base (multiplicador).
var wheel_offset := 0.0 ## Quanto as rodas saem para fora (m).
var final_drive := 1.0 ## Relação final: >1 acelera mais e perde final.

var paint_index := 0
var bodykit_index := 0
var wheel_style := 0
var lights_on := true
var neon_on := true
var drivetrain := "RWD" ## "RWD", "FWD" ou "AWD".

# --- Referências recebidas no setup ----------------------------------------
var _car: Node3D
var _physics: Node
var _visual_root: Node3D
var _camera: Camera3D
var _underglow: OmniLight3D
var _headlights: Array = []
var _tail_materials: Array = []
var _neon_materials: Array = []
var _wheel_pivots: Array = []
var _is_setup := false

# Bases capturadas no setup para aplicar offsets sem acumular erro.
var _wheel_base_positions: Array[Vector3] = []
var _wheel_base_rotations: Array[Vector3] = []
var _wheel_base_scales: Array[Vector3] = []
var _applied_ride_height := 0.0

# Materiais duplicados uma única vez: {material, has_texture, base_albedo}.
var _paint_entries: Array[Dictionary] = []
var _wheel_entries: Array[Dictionary] = []

# Body kit procedural: um grupo por kit, só o ativo fica visível.
var _bodykit_root: Node3D
var _bodykit_groups: Array[Node3D] = []
var _carbon_material: StandardMaterial3D
var _accent_material: StandardMaterial3D
# Limites do carro no espaço local do visual_root (medidos no setup).
var _bounds_half_width := 0.9
var _bounds_front_z := -2.2
var _bounds_rear_z := 2.2
var _bounds_height := 1.3

# --- Câmera de garagem ------------------------------------------------------
var _garage_camera_active := false
var _cam_yaw := 0.65
var _cam_pitch := 0.32
var _cam_distance := 6.8
var _cam_target_yaw := 0.65
var _cam_target_pitch := 0.32
var _cam_target_distance := 6.8
var _focus_index := 0 # 0 = carro, 1 = personagem.
var _focus_offset_current := Vector3.ZERO
var _focus_height_current := 0.55
var _touches: Dictionary = {} # índice do toque -> Vector2 (posição).
var _pinch_distance := 0.0
var _mouse_dragging := false


func _ready() -> void:
	# Sem input até a garagem ser ativada explicitamente.
	set_process_unhandled_input(false)
	_cam_distance = garage_distance
	_cam_target_distance = garage_distance


## Liga este tuning ao carro. Pode ser chamado de novo com as mesmas
## referências sem duplicar materiais/body kit. Carrega o JSON salvo
## (se existir) e aplica tudo uma vez.
func setup(car: Node3D, physics: Node, visual_root: Node3D, camera: Camera3D,
		underglow: OmniLight3D, headlights: Array, tail_materials: Array,
		neon_materials: Array, wheel_pivots: Array) -> void:
	var same_visual := _is_setup and visual_root != null and visual_root == _visual_root
	_car = car
	_physics = physics
	_visual_root = visual_root
	_camera = camera
	_underglow = underglow
	_headlights = headlights
	_tail_materials = tail_materials
	_neon_materials = neon_materials
	_wheel_pivots = wheel_pivots

	_capture_wheel_bases()
	if not same_visual:
		_paint_entries.clear()
		_wheel_entries.clear()
		_measure_bounds()
		_collect_paint_materials()
		_collect_wheel_materials()
		_build_bodykits()
	_is_setup = true
	if not load_setup():
		apply_all()


## Aplica o estado atual inteiro: física, altura, rodas, pintura, body kit,
## estilo de roda, faróis/lanternas e neon. Chamar só quando algo muda.
## Recoleta materiais apos trocar o modelo do carro na garagem.
func refresh_paint_materials() -> void:
	_paint_entries.clear()
	_measure_bounds()
	_collect_paint_materials()
	_apply_paint()


func apply_all() -> void:
	_apply_physics()
	_apply_stance()
	_apply_paint()
	_apply_bodykit()
	_apply_wheel_style()
	_apply_lights()


## Sobe um upgrade (0..5). Retorna false se já estiver no máximo ou se o
## tipo for desconhecido. Salva automaticamente ao conseguir.
func upgrade(kind: String) -> bool:
	var normalized := _normalize_kind(kind)
	if normalized.is_empty():
		return false
	var level := _get_level(normalized)
	if level >= MAX_LEVEL:
		return false
	_set_level(normalized, level + 1)
	apply_all()
	save_setup()
	upgrade_applied.emit(normalized, level + 1)
	return true


## Nível atual de um upgrade (0..5), ou -1 se o tipo for desconhecido.
func get_level(kind: String) -> int:
	var normalized := _normalize_kind(kind)
	if normalized.is_empty():
		return -1
	return _get_level(normalized)


## Define um slider (ride_height, spring_stiffness, camber, grip,
## wheel_offset, final_drive) com clamp para a faixa válida. Aplica na hora
## só o necessário (física + postura), sem repintar nem reconstruir nada.
## Não salva: a UI deve chamar save_setup() ao soltar o slider.
func set_slider_value(key: String, value: float) -> void:
	if not SLIDER_RANGES.has(key):
		return
	var range_v: Vector2 = SLIDER_RANGES[key]
	var clamped := clampf(value, range_v.x, range_v.y)
	match key:
		"ride_height":
			ride_height = clamped
		"spring_stiffness":
			spring_stiffness = clamped
		"camber":
			camber = clamped
		"grip":
			grip = clamped
		"wheel_offset":
			wheel_offset = clamped
		"final_drive":
			final_drive = clamped
	_apply_physics()
	_apply_stance()
	slider_changed.emit(key, clamped)


## Valor atual de um slider, ou 0.0 se a chave for desconhecida.
func get_slider_value(key: String) -> float:
	match key:
		"ride_height":
			return ride_height
		"spring_stiffness":
			return spring_stiffness
		"camber":
			return camber
		"grip":
			return grip
		"wheel_offset":
			return wheel_offset
		"final_drive":
			return final_drive
	return 0.0


## Próxima pintura da paleta. Retorna a cor aplicada.
func cycle_paint() -> Color:
	paint_index = (paint_index + 1) % PAINT_COLORS.size()
	_apply_paint()
	_apply_lights() # O neon acompanha a cor da pintura.
	save_setup()
	var color: Color = PAINT_COLORS[paint_index]
	paint_changed.emit(color, paint_index)
	return color


## Próximo body kit (0 nenhum, 1 street, 2 drift, 3 track).
func cycle_bodykit() -> int:
	bodykit_index = (bodykit_index + 1) % BODYKIT_COUNT
	_apply_bodykit()
	save_setup()
	bodykit_changed.emit(bodykit_index)
	return bodykit_index


## Próximo estilo de roda (material + escala segura do pivô).
func cycle_wheel_style() -> int:
	wheel_style = (wheel_style + 1) % WHEEL_STYLE_COUNT
	_apply_wheel_style()
	save_setup()
	wheel_style_changed.emit(wheel_style)
	return wheel_style


## Liga/desliga faróis e lanternas. Retorna o novo estado.
func toggle_headlights() -> bool:
	lights_on = not lights_on
	_apply_lights()
	save_setup()
	lights_toggled.emit(lights_on)
	return lights_on


## Liga/desliga neon/underglow. Retorna o novo estado.
func toggle_neon() -> bool:
	neon_on = not neon_on
	_apply_lights()
	save_setup()
	neon_toggled.emit(neon_on)
	return neon_on


## Troca a tração ("RWD"/"FWD"/"AWD"). Retorna false se inválida.
func set_drivetrain(value: String) -> bool:
	var normalized := value.strip_edges().to_upper()
	if not DRIVETRAINS.has(normalized):
		return false
	drivetrain = normalized
	_apply_physics()
	save_setup()
	return true


## Volta tudo para o padrão de fábrica e aplica (sem apagar o JSON até salvar).
func reset_defaults() -> void:
	engine_level = 0
	turbo_level = 0
	transmission_level = 0
	brake_level = 0
	weight_level = 0
	tire_level = 0
	nitro_level = 0
	ride_height = 0.0
	spring_stiffness = 1.0
	camber = -1.0
	grip = 1.0
	wheel_offset = 0.0
	final_drive = 1.0
	paint_index = 0
	bodykit_index = 0
	wheel_style = 0
	lights_on = true
	neon_on = true
	drivetrain = "RWD"
	apply_all()


## Dicionário completo do estado (mesmo formato do JSON e útil para a UI).
func get_setup_dict() -> Dictionary:
	return {
		"version": SAVE_VERSION,
		"engine_level": engine_level,
		"turbo_level": turbo_level,
		"transmission_level": transmission_level,
		"brake_level": brake_level,
		"weight_level": weight_level,
		"tire_level": tire_level,
		"nitro_level": nitro_level,
		"ride_height": ride_height,
		"spring_stiffness": spring_stiffness,
		"camber": camber,
		"grip": grip,
		"wheel_offset": wheel_offset,
		"final_drive": final_drive,
		"paint_index": paint_index,
		"bodykit_index": bodykit_index,
		"wheel_style": wheel_style,
		"lights_on": lights_on,
		"neon_on": neon_on,
		"drivetrain": drivetrain,
	}


## Salva o setup completo em user://car_setup.json. Retorna sucesso.
func save_setup() -> bool:
	var file := FileAccess.open(SAVE_PATH, FileAccess.WRITE)
	if file == null:
		push_warning("CarTuningGarage: não consegui salvar em " + SAVE_PATH)
		return false
	file.store_string(JSON.stringify(get_setup_dict(), "\t"))
	file.close()
	setup_saved.emit()
	return true


## Carrega user://car_setup.json com validação de tipo e faixa de cada campo.
## Arquivo ausente/corrompido mantém os valores atuais e retorna false.
func load_setup() -> bool:
	if not FileAccess.file_exists(SAVE_PATH):
		return false
	var file := FileAccess.open(SAVE_PATH, FileAccess.READ)
	if file == null:
		return false
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not (parsed is Dictionary):
		push_warning("CarTuningGarage: car_setup.json inválido, mantendo padrão.")
		return false
	var data := parsed as Dictionary
	engine_level = _read_int(data, "engine_level", engine_level, 0, MAX_LEVEL)
	turbo_level = _read_int(data, "turbo_level", turbo_level, 0, MAX_LEVEL)
	transmission_level = _read_int(data, "transmission_level", transmission_level, 0, MAX_LEVEL)
	brake_level = _read_int(data, "brake_level", brake_level, 0, MAX_LEVEL)
	weight_level = _read_int(data, "weight_level", weight_level, 0, MAX_LEVEL)
	tire_level = _read_int(data, "tire_level", tire_level, 0, MAX_LEVEL)
	nitro_level = _read_int(data, "nitro_level", nitro_level, 0, MAX_LEVEL)
	ride_height = _read_slider(data, "ride_height", ride_height)
	spring_stiffness = _read_slider(data, "spring_stiffness", spring_stiffness)
	camber = _read_slider(data, "camber", camber)
	grip = _read_slider(data, "grip", grip)
	wheel_offset = _read_slider(data, "wheel_offset", wheel_offset)
	final_drive = _read_slider(data, "final_drive", final_drive)
	paint_index = _read_int(data, "paint_index", paint_index, 0, PAINT_COLORS.size() - 1)
	bodykit_index = _read_int(data, "bodykit_index", bodykit_index, 0, BODYKIT_COUNT - 1)
	wheel_style = _read_int(data, "wheel_style", wheel_style, 0, WHEEL_STYLE_COUNT - 1)
	lights_on = _read_bool(data, "lights_on", lights_on)
	neon_on = _read_bool(data, "neon_on", neon_on)
	var saved_drivetrain := str(data.get("drivetrain", drivetrain)).to_upper()
	if DRIVETRAINS.has(saved_drivetrain):
		drivetrain = saved_drivetrain
	if _is_setup:
		apply_all()
	setup_loaded.emit()
	return true


# --- Câmera de garagem ------------------------------------------------------

## Ativa/desativa a câmera de garagem. Inativa: input desligado de verdade
## (set_process_unhandled_input(false)), então arrastar na corrida ou nos
## menus nunca gira a câmera. Ativa: a câmera vira a atual da cena.
func set_garage_camera_active(active: bool) -> void:
	_garage_camera_active = active
	set_process_unhandled_input(active)
	_touches.clear()
	_pinch_distance = 0.0
	_mouse_dragging = false
	if active and _camera != null:
		_camera.current = true


func is_garage_camera_active() -> bool:
	return _garage_camera_active


## Alterna o foco entre carro (0) e personagem (1). Também é chamado pelo
## toque duplo/clique duplo. Retorna o novo índice de foco.
func cycle_focus() -> int:
	_focus_index = 1 - _focus_index
	_cam_target_distance = 3.6 if _focus_index == 1 else garage_distance
	focus_changed.emit(_focus_index)
	return _focus_index


## Move a câmera em órbita ao redor de `center` (posição global do carro).
## Chamar a cada frame enquanto a garagem estiver ativa; inativa é no-op.
## Sem alocações: só matemática escalar e look_at.
func update_garage_camera(delta: float, center: Vector3) -> void:
	if not _garage_camera_active or _camera == null or not _camera.is_inside_tree():
		return
	var weight := 1.0 - exp(-8.0 * maxf(delta, 0.0))
	_cam_yaw = lerp_angle(_cam_yaw, _cam_target_yaw, weight)
	_cam_pitch = lerpf(_cam_pitch, _cam_target_pitch, weight)
	_cam_distance = lerpf(_cam_distance, _cam_target_distance, weight)
	var target_offset := character_offset if _focus_index == 1 else Vector3.ZERO
	_focus_offset_current = _focus_offset_current.lerp(target_offset, weight)
	_focus_height_current = lerpf(_focus_height_current,
			0.95 if _focus_index == 1 else 0.55, weight)
	var focus := center + _focus_offset_current + Vector3(0.0, _focus_height_current, 0.0)
	var cos_pitch := cos(_cam_pitch)
	var offset := Vector3(
		sin(_cam_yaw) * cos_pitch,
		sin(_cam_pitch),
		cos(_cam_yaw) * cos_pitch) * _cam_distance
	_camera.global_position = focus + offset
	if _camera.global_position.distance_squared_to(focus) > 0.0001:
		_camera.look_at(focus, Vector3.UP)


## Input só chega aqui com a garagem ativa (ver set_garage_camera_active) e
## só o que a UI não consumiu (_unhandled_input), então sliders/botões da
## garagem continuam funcionando sem girar a câmera junto.
func _unhandled_input(event: InputEvent) -> void:
	if not _garage_camera_active:
		return
	if event is InputEventScreenTouch:
		var touch := event as InputEventScreenTouch
		if touch.pressed:
			_touches[touch.index] = touch.position
			if touch.double_tap:
				cycle_focus()
			if _touches.size() == 2:
				_pinch_distance = _current_pinch_distance()
		else:
			_touches.erase(touch.index)
			if _touches.size() < 2:
				_pinch_distance = 0.0
	elif event is InputEventScreenDrag:
		var drag := event as InputEventScreenDrag
		if _touches.has(drag.index):
			_touches[drag.index] = drag.position
		if _touches.size() >= 2:
			var new_distance := _current_pinch_distance()
			if _pinch_distance > 1.0 and new_distance > 1.0:
				_zoom_by(_pinch_distance / new_distance)
			_pinch_distance = new_distance
		else:
			_orbit_by(drag.relative)
	elif event is InputEventMouseButton:
		var button := event as InputEventMouseButton
		match button.button_index:
			MOUSE_BUTTON_WHEEL_UP:
				if button.pressed:
					_zoom_by(0.92)
			MOUSE_BUTTON_WHEEL_DOWN:
				if button.pressed:
					_zoom_by(1.08)
			MOUSE_BUTTON_LEFT:
				_mouse_dragging = button.pressed
				if button.pressed and button.double_click:
					cycle_focus()
	elif event is InputEventMouseMotion:
		var motion := event as InputEventMouseMotion
		if _mouse_dragging or (motion.button_mask & MOUSE_BUTTON_MASK_LEFT) != 0:
			_orbit_by(motion.relative)
	elif event is InputEventMagnifyGesture:
		var magnify := event as InputEventMagnifyGesture
		if magnify.factor > 0.0:
			_zoom_by(1.0 / magnify.factor)


func _orbit_by(relative: Vector2) -> void:
	_cam_target_yaw = wrapf(_cam_target_yaw - relative.x * 0.008, -PI, PI)
	_cam_target_pitch = clampf(_cam_target_pitch + relative.y * 0.006, -0.05, 1.15)


func _zoom_by(factor: float) -> void:
	_cam_target_distance = clampf(_cam_target_distance * factor,
			garage_min_distance, garage_max_distance)


func _current_pinch_distance() -> float:
	var positions: Array = _touches.values()
	if positions.size() < 2:
		return 0.0
	var first: Vector2 = positions[0]
	var second: Vector2 = positions[1]
	return first.distance_to(second)


# --- Aplicação interna ------------------------------------------------------

func _normalize_kind(kind: String) -> String:
	var normalized := kind.strip_edges().to_lower()
	if UPGRADE_ALIASES.has(normalized):
		normalized = str(UPGRADE_ALIASES[normalized])
	return normalized if UPGRADE_KINDS.has(normalized) else ""


func _get_level(kind: String) -> int:
	match kind:
		"engine":
			return engine_level
		"turbo":
			return turbo_level
		"transmission":
			return transmission_level
		"brake":
			return brake_level
		"weight":
			return weight_level
		"tire":
			return tire_level
		"nitro":
			return nitro_level
	return 0


func _set_level(kind: String, level: int) -> void:
	var clamped := clampi(level, 0, MAX_LEVEL)
	match kind:
		"engine":
			engine_level = clamped
		"turbo":
			turbo_level = clamped
		"transmission":
			transmission_level = clamped
		"brake":
			brake_level = clamped
		"weight":
			weight_level = clamped
		"tire":
			tire_level = clamped
		"nitro":
			nitro_level = clamped


## Monta o dicionário de tuning (níveis crus + derivados) e entrega para
## physics.apply_tuning(dict), se existir. Também ajusta a massa quando o
## carro é RigidBody3D ou a física expõe uma propriedade `mass`.
func _apply_physics() -> void:
	var mass_kg := base_mass_kg * (1.0 - 0.04 * float(weight_level))
	if _car is RigidBody3D:
		(_car as RigidBody3D).mass = mass_kg
	if _physics != null and "mass" in _physics:
		_physics.set("mass", mass_kg)
	if _physics == null or not _physics.has_method("apply_tuning"):
		return
	var tuning := {
		# Níveis crus, nos dois nomes possíveis.
		"engine": engine_level, "engine_level": engine_level,
		"turbo": turbo_level, "turbo_level": turbo_level,
		"transmission": transmission_level, "transmission_level": transmission_level,
		"brake": brake_level, "brake_level": brake_level,
		"weight": weight_level, "weight_level": weight_level,
		"tire": tire_level, "tire_level": tire_level,
		"nitro": nitro_level, "nitro_level": nitro_level,
		# Sliders convertidos para as unidades absolutas do
		# CarPhysicsController (apply_tuning): altura de suspensão em m,
		# rigidez em N/m, grip absoluto, relação final absoluta e tração
		# como enum int (RWD=0, AWD=1, FWD=2). Os valores crus do slider
		# vão junto com sufixo _slider para quem preferir multiplicador.
		"ride_height": 0.34 + ride_height,
		"ride_height_slider": ride_height,
		"spring_stiffness": 52000.0 * spring_stiffness,
		"spring_stiffness_slider": spring_stiffness,
		"camber": camber,
		"camber_deg": camber,
		"grip": 1.35 * grip,
		"grip_slider": grip,
		"wheel_offset": wheel_offset,
		"final_drive": 3.70 * final_drive,
		"final_drive_slider": final_drive,
		"drivetrain": {"RWD": 0, "AWD": 1, "FWD": 2}.get(drivetrain, 0),
		"drivetrain_name": drivetrain,
		# Derivados prontos para a física multiplicar.
		"mass_kg": mass_kg,
		"power_mult": 1.0 + 0.11 * engine_level + 0.07 * turbo_level,
		"torque_mult": 1.0 + 0.09 * engine_level + 0.10 * turbo_level,
		"boost_bar": 0.45 + 0.18 * turbo_level,
		"top_speed_mult": (1.0 + 0.03 * engine_level + 0.02 * transmission_level)
				/ final_drive,
		"acceleration_mult": (1.0 + 0.08 * engine_level + 0.05 * transmission_level)
				* final_drive,
		"shift_time": maxf(0.32 - 0.035 * transmission_level, 0.14),
		"brake_mult": 1.0 + 0.14 * brake_level,
		"grip_mult": grip * (1.0 + 0.07 * tire_level),
		"spring_rate_mult": spring_stiffness,
		"nitro_power_mult": 1.0 + 0.16 * nitro_level,
		"nitro_duration": 3.0 + 0.8 * nitro_level,
		"nitro_capacity_mult": 1.0 + 0.2 * nitro_level,
	}
	_physics.call("apply_tuning", tuning)


## Altura visual (delta, sem acumular) + offset lateral e cambagem das rodas.
func _apply_stance() -> void:
	if _visual_root != null:
		_visual_root.position.y += ride_height - _applied_ride_height
	_applied_ride_height = ride_height
	var camber_rad := deg_to_rad(camber)
	for i in _wheel_pivots.size():
		var pivot := _wheel_pivots[i] as Node3D
		if pivot == null or i >= _wheel_base_positions.size():
			continue
		var base_pos := _wheel_base_positions[i]
		var side := signf(base_pos.x)
		if is_zero_approx(side):
			side = -1.0 if i % 2 == 0 else 1.0
		pivot.position = base_pos + Vector3(side * wheel_offset, 0.0, 0.0)
		var base_rot := _wheel_base_rotations[i]
		# Cambagem negativa = topo para dentro (sinal depende do lado).
		pivot.rotation = Vector3(base_rot.x, pivot.rotation.y,
				base_rot.z - camber_rad * side)


## Tingimento da pintura preservando a textura: albedo_color multiplica o
## albedo_texture. Metallic/roughness/clearcoat vêm da tabela de acabamentos.
func _apply_paint() -> void:
	var color: Color = PAINT_COLORS[clampi(paint_index, 0, PAINT_COLORS.size() - 1)]
	var finish: Vector3 = PAINT_FINISHES[clampi(paint_index, 0, PAINT_FINISHES.size() - 1)]
	for entry in _paint_entries:
		var material := entry["material"] as StandardMaterial3D
		if material == null:
			continue
		if bool(entry["has_texture"]):
			# Suaviza o tingimento sobre textura colorida para não fechar demais.
			material.albedo_color = color.lerp(Color.WHITE, 0.18)
		else:
			material.albedo_color = color
		material.metallic = finish.x
		material.roughness = finish.y
		material.clearcoat_enabled = true
		material.clearcoat = finish.z
		material.clearcoat_roughness = 0.08 + finish.y * 0.3
	if _accent_material != null:
		_accent_material.albedo_color = color


func _apply_bodykit() -> void:
	for i in _bodykit_groups.size():
		_bodykit_groups[i].visible = i == bodykit_index


## Estilo de roda por material (multiplica a cor base, textura intacta) e
## escala pequena/segura do pivô.
func _apply_wheel_style() -> void:
	var style := clampi(wheel_style, 0, WHEEL_STYLE_COUNT - 1)
	var tint: Color = WHEEL_STYLE_COLORS[style]
	var finish: Vector2 = WHEEL_STYLE_FINISHES[style]
	for entry in _wheel_entries:
		var material := entry["material"] as StandardMaterial3D
		if material == null:
			continue
		var base_albedo: Color = entry["base_albedo"]
		material.albedo_color = base_albedo * tint
		material.metallic = finish.x
		material.roughness = finish.y
	var scale_factor: float = WHEEL_STYLE_SCALES[style]
	for i in _wheel_pivots.size():
		var pivot := _wheel_pivots[i] as Node3D
		if pivot != null and i < _wheel_base_scales.size():
			pivot.scale = _wheel_base_scales[i] * scale_factor


## Faróis (SpotLight3D/Light3D ou material emissivo), lanternas, neon e
## underglow. Sombras do underglow sempre desligadas (custo mobile).
func _apply_lights() -> void:
	for item in _headlights:
		if item is Light3D:
			var light := item as Light3D
			light.visible = lights_on
			if light.light_energy <= 0.01:
				light.light_energy = 5.0
			if light is SpotLight3D:
				var spot := light as SpotLight3D
				if spot.spot_range <= 0.01:
					spot.spot_range = 35.0
				if spot.spot_angle <= 0.01:
					spot.spot_angle = 38.0
		elif item is StandardMaterial3D:
			var material := item as StandardMaterial3D
			material.emission_enabled = true
			material.emission = Color(1.0, 0.97, 0.88)
			material.emission_energy_multiplier = 4.0 if lights_on else 0.15
	for item in _tail_materials:
		if item is StandardMaterial3D:
			var material := item as StandardMaterial3D
			material.emission_enabled = true
			material.emission = Color(1.0, 0.05, 0.04)
			material.albedo_color = Color(0.25, 0.02, 0.02)
			material.emission_energy_multiplier = 2.6 if lights_on else 0.6
	var neon_color := _neon_color()
	for item in _neon_materials:
		if item is StandardMaterial3D:
			var material := item as StandardMaterial3D
			material.emission_enabled = true
			material.emission = neon_color
			material.albedo_color = neon_color.darkened(0.75)
			material.emission_energy_multiplier = 3.5 if neon_on else 0.1
	if _underglow != null:
		_underglow.visible = neon_on
		_underglow.light_color = neon_color
		_underglow.light_energy = 2.4
		_underglow.omni_range = maxf(_underglow.omni_range, 4.2)
		_underglow.shadow_enabled = false


func _neon_color() -> Color:
	var paint: Color = PAINT_COLORS[clampi(paint_index, 0, PAINT_COLORS.size() - 1)]
	# Pintura original/branca ou muito escura: neon ciano clássico.
	if paint.get_luminance() > 0.85 or paint.get_luminance() < 0.08:
		return Color(0.15, 0.85, 1.0)
	return paint.lightened(0.15)


# --- Coleta e construção (uma vez no setup) ---------------------------------

func _capture_wheel_bases() -> void:
	_wheel_base_positions.clear()
	_wheel_base_rotations.clear()
	_wheel_base_scales.clear()
	for item in _wheel_pivots:
		var pivot := item as Node3D
		if pivot == null:
			_wheel_base_positions.append(Vector3.ZERO)
			_wheel_base_rotations.append(Vector3.ZERO)
			_wheel_base_scales.append(Vector3.ONE)
		else:
			_wheel_base_positions.append(pivot.position)
			_wheel_base_rotations.append(pivot.rotation)
			_wheel_base_scales.append(pivot.scale)


## Mede os limites do visual no espaço local para posicionar o body kit
## proporcional ao GLB real. Sem visual na árvore, mantém os padrões.
func _measure_bounds() -> void:
	_bounds_half_width = 0.9
	_bounds_front_z = -2.2
	_bounds_rear_z = 2.2
	_bounds_height = 1.3
	if _visual_root == null or not _visual_root.is_inside_tree():
		return
	var inverse := _visual_root.global_transform.affine_inverse()
	var found := false
	var min_point := Vector3.INF
	var max_point := -Vector3.INF
	for mesh_instance in _all_mesh_instances(_visual_root):
		if _is_under_wheel_pivot(mesh_instance) or _is_under_bodykit(mesh_instance):
			continue # body kit nao pode inflar a propria medida a cada troca
		var world_aabb := mesh_instance.global_transform * mesh_instance.get_aabb()
		for corner_index in 8:
			var corner := world_aabb.position + Vector3(
				world_aabb.size.x if corner_index & 1 else 0.0,
				world_aabb.size.y if corner_index & 2 else 0.0,
				world_aabb.size.z if corner_index & 4 else 0.0)
			var local := inverse * corner
			min_point = min_point.min(local)
			max_point = max_point.max(local)
			found = true
	if not found or max_point.z - min_point.z < 0.5:
		return
	_bounds_half_width = clampf(maxf(absf(min_point.x), absf(max_point.x)), 0.5, 1.4)
	_bounds_front_z = min_point.z
	_bounds_rear_z = max_point.z
	_bounds_height = clampf(max_point.y, 0.7, 2.2)


## Duplica (uma vez) os materiais "pintáveis" da carroceria. Critério:
## StandardMaterial3D sem emissão, fora das rodas, nome sem palavra excluída
## (vidro/pneu/luz...) e com textura ou cor saturada. Se nada passar no
## critério, cai para todos os materiais não excluídos — melhor tingir algo
## do que a pintura não fazer nada.
func _collect_paint_materials() -> void:
	if _visual_root == null:
		return
	var duplicated: Dictionary = {} # instance_id original -> material duplicado.
	var fallback: Array[Dictionary] = []
	for mesh_instance in _all_mesh_instances(_visual_root):
		if _is_under_wheel_pivot(mesh_instance) or _is_under_bodykit(mesh_instance):
			continue
		for surface in mesh_instance.get_surface_override_material_count():
			var material := _surface_material(mesh_instance, surface)
			if material == null or material.emission_enabled:
				continue
			if _name_is_excluded(mesh_instance.name) or _name_is_excluded(material.resource_name):
				continue
			var entry := _duplicate_entry(mesh_instance, surface, material, duplicated)
			var saturated := material.albedo_color.s > 0.10
			if material.albedo_texture != null or saturated:
				if not _paint_entries.has(entry):
					_paint_entries.append(entry)
			elif not fallback.has(entry):
				fallback.append(entry)
	if _paint_entries.is_empty():
		_paint_entries = fallback


func _collect_wheel_materials() -> void:
	var duplicated: Dictionary = {}
	for item in _wheel_pivots:
		var pivot := item as Node3D
		if pivot == null:
			continue
		for mesh_instance in _all_mesh_instances(pivot):
			for surface in mesh_instance.get_surface_override_material_count():
				var material := _surface_material(mesh_instance, surface)
				if material == null or material.emission_enabled:
					continue
				var entry := _duplicate_entry(mesh_instance, surface, material, duplicated)
				if not _wheel_entries.has(entry):
					_wheel_entries.append(entry)


func _surface_material(mesh_instance: MeshInstance3D, surface: int) -> StandardMaterial3D:
	var material := mesh_instance.get_surface_override_material(surface)
	if material == null and mesh_instance.mesh != null:
		material = mesh_instance.mesh.surface_get_material(surface)
	return material as StandardMaterial3D


## Duplica o material (compartilhando a cópia entre superfícies que usavam o
## mesmo original) e instala a cópia como override, sem tocar na textura.
func _duplicate_entry(mesh_instance: MeshInstance3D, surface: int,
		material: StandardMaterial3D, duplicated: Dictionary) -> Dictionary:
	var key := material.get_instance_id()
	var copy := duplicated.get(key) as StandardMaterial3D
	if copy == null:
		copy = material.duplicate() as StandardMaterial3D
		duplicated[key] = copy
	mesh_instance.set_surface_override_material(surface, copy)
	return {
		"material": copy,
		"has_texture": material.albedo_texture != null,
		"base_albedo": material.albedo_color,
	}


func _all_mesh_instances(root: Node) -> Array[MeshInstance3D]:
	var result: Array[MeshInstance3D] = []
	var stack: Array[Node] = [root]
	while not stack.is_empty():
		var node: Node = stack.pop_back()
		if node is MeshInstance3D:
			result.append(node as MeshInstance3D)
		for child in node.get_children():
			stack.append(child)
	return result


func _is_under_wheel_pivot(node: Node) -> bool:
	for item in _wheel_pivots:
		var pivot := item as Node
		if pivot != null and (node == pivot or pivot.is_ancestor_of(node)):
			return true
	return false


func _is_under_bodykit(node: Node) -> bool:
	return _bodykit_root != null and (_bodykit_root == node
			or _bodykit_root.is_ancestor_of(node))


func _name_is_excluded(node_name: StringName) -> bool:
	var lower := str(node_name).to_lower()
	for word in PAINT_EXCLUDED_WORDS:
		if lower.contains(word):
			return true
	return false


## Constrói os 4 kits procedurais uma única vez (caixas em carbono + detalhe
## na cor da pintura) e alterna só a visibilidade. Posições proporcionais
## aos limites medidos do GLB; frente em -Z.
func _build_bodykits() -> void:
	if _bodykit_root != null and is_instance_valid(_bodykit_root):
		_bodykit_root.queue_free()
	_bodykit_groups.clear()
	if _visual_root == null:
		return
	_carbon_material = StandardMaterial3D.new()
	_carbon_material.albedo_color = Color(0.05, 0.05, 0.06)
	_carbon_material.metallic = 0.6
	_carbon_material.roughness = 0.42
	_accent_material = StandardMaterial3D.new()
	_accent_material.albedo_color = Color.WHITE
	_accent_material.metallic = 0.7
	_accent_material.roughness = 0.3
	_accent_material.clearcoat_enabled = true
	_accent_material.clearcoat = 0.8

	_bodykit_root = Node3D.new()
	_bodykit_root.name = "BodyKitProcedural"
	_visual_root.add_child(_bodykit_root)
	var w := _bounds_half_width
	var front := _bounds_front_z
	var rear := _bounds_rear_z
	var length := rear - front
	var center_z := (front + rear) * 0.5

	# Kit 0: nenhum (grupo vazio, mantém o índice alinhado).
	_bodykit_groups.append(_new_kit_group("KitNenhum"))

	# Kit 1 street: splitter dianteiro + saias laterais discretas.
	var street := _new_kit_group("KitStreet")
	_add_box(street, Vector3(0.0, 0.08, front + 0.1),
			Vector3(w * 2.02, 0.07, 0.45), _carbon_material)
	_add_box(street, Vector3(-w - 0.02, 0.15, center_z),
			Vector3(0.09, 0.2, length * 0.52), _carbon_material)
	_add_box(street, Vector3(w + 0.02, 0.15, center_z),
			Vector3(0.09, 0.2, length * 0.52), _carbon_material)
	_add_box(street, Vector3(0.0, 0.1, rear - 0.05),
			Vector3(w * 1.8, 0.16, 0.3), _carbon_material)
	_bodykit_groups.append(street)

	# Kit 2 drift: saias largas, splitter maior e aerofólio alto.
	var drift := _new_kit_group("KitDrift")
	_add_box(drift, Vector3(0.0, 0.07, front + 0.05),
			Vector3(w * 2.16, 0.08, 0.55), _carbon_material)
	_add_box(drift, Vector3(-w - 0.07, 0.18, center_z),
			Vector3(0.16, 0.26, length * 0.58), _accent_material)
	_add_box(drift, Vector3(w + 0.07, 0.18, center_z),
			Vector3(0.16, 0.26, length * 0.58), _accent_material)
	_add_wing(drift, rear - 0.12, _bounds_height * 0.92, w * 1.95)
	_bodykit_groups.append(drift)

	# Kit 3 track: splitter, difusor com aletas e aerofólio baixo.
	var track := _new_kit_group("KitTrack")
	_add_box(track, Vector3(0.0, 0.07, front + 0.08),
			Vector3(w * 2.1, 0.07, 0.5), _carbon_material)
	_add_box(track, Vector3(-w - 0.04, 0.14, center_z),
			Vector3(0.12, 0.18, length * 0.55), _carbon_material)
	_add_box(track, Vector3(w + 0.04, 0.14, center_z),
			Vector3(0.12, 0.18, length * 0.55), _carbon_material)
	_add_box(track, Vector3(0.0, 0.17, rear - 0.02),
			Vector3(w * 1.85, 0.3, 0.34), _carbon_material)
	for fin_index in 5:
		var fin_x := lerpf(-w * 0.72, w * 0.72, float(fin_index) / 4.0)
		_add_box(track, Vector3(fin_x, 0.15, rear + 0.02),
				Vector3(0.03, 0.26, 0.4), _accent_material)
	_add_wing(track, rear - 0.18, _bounds_height * 0.8, w * 1.85)
	_bodykit_groups.append(track)


func _new_kit_group(group_name: String) -> Node3D:
	var group := Node3D.new()
	group.name = group_name
	group.visible = false
	_bodykit_root.add_child(group)
	return group


func _add_wing(parent: Node3D, z: float, height: float, width: float) -> void:
	_add_box(parent, Vector3(-width * 0.32, height * 0.72, z),
			Vector3(0.06, height * 0.55, 0.1), _carbon_material)
	_add_box(parent, Vector3(width * 0.32, height * 0.72, z),
			Vector3(0.06, height * 0.55, 0.1), _carbon_material)
	var blade := _add_box(parent, Vector3(0.0, height, z),
			Vector3(width, 0.05, 0.38), _carbon_material)
	blade.rotation.x = deg_to_rad(-9.0)
	_add_box(parent, Vector3(-width * 0.5, height, z),
			Vector3(0.04, 0.22, 0.42), _accent_material)
	_add_box(parent, Vector3(width * 0.5, height, z),
			Vector3(0.04, 0.22, 0.42), _accent_material)


func _add_box(parent: Node3D, position: Vector3, size: Vector3,
		material: Material) -> MeshInstance3D:
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh.material = material
	var instance := MeshInstance3D.new()
	instance.mesh = mesh
	instance.position = position
	instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	parent.add_child(instance)
	return instance


# --- Leitura validada do JSON ------------------------------------------------

func _read_int(data: Dictionary, key: String, fallback: int,
		min_value: int, max_value: int) -> int:
	var value: Variant = data.get(key, fallback)
	if value is int or value is float:
		return clampi(int(value), min_value, max_value)
	return fallback


func _read_slider(data: Dictionary, key: String, fallback: float) -> float:
	var value: Variant = data.get(key, fallback)
	if value is int or value is float:
		var range_v: Vector2 = SLIDER_RANGES[key]
		return clampf(float(value), range_v.x, range_v.y)
	return fallback


func _read_bool(data: Dictionary, key: String, fallback: bool) -> bool:
	var value: Variant = data.get(key, fallback)
	return value if value is bool else fallback
