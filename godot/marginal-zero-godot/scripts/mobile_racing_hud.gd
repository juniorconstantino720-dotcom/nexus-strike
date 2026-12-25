class_name MobileRacingHud
extends CanvasLayer
## Marginal Zero — HUD touch de corrida (Godot 4.8, mobile, paisagem).
##
## Conteúdo: minimapa circular, conta-giros/velocímetro/marcha/boost/nitro,
## texto de drift animado, texto de corrida, popup e botões touch
## (setas, GAS, FREIO, DRIFT, NITRO, CÂMERA, FAROL, pausa).
##
## Multi-touch PRÓPRIO (sem TouchScreenButton): cada dedo é rastreado pelo
## `index` do InputEventScreenTouch em _input, então acelerar + esterçar +
## drift/freio/nitro ao mesmo tempo funciona sem um botão roubar o toque do
## outro. Arrastar o dedo para outro botão transfere o toque (ex.: esquerda
## -> direita sem soltar); soltar/cancelar libera só aquele dedo.
## Texturas dos botões geradas em código (retângulo arredondado neon) com
## Label legível por cima. Layout responsivo ao resize, com margem de
## safe area aproximada. Visual azul/neon coerente com o jogo.
##
## Uso típico pelo main:
##   var hud := MobileRacingHud.new()
##   add_child(hud)
##   hud.touch_input.connect(_on_touch_input)   # action, pressed
##   hud.pause_requested.connect(...)
##   hud.camera_requested.connect(...)
##   hud.light_requested.connect(...)
##   hud.set_drive_visible(false)               # lobby/garagem: não bloqueia
##   # dirigindo, todo frame (barato: redesenho com throttle interno):
##   hud.update_telemetry(kmh, rpm, gear, boost, nitro)
##   hud.update_minimap(Vector2(car.x, car.z), heading, checkpoint_xz, traffic_xz)
##
## Convenções:
##  - actions de direção: "left", "right", "gas", "brake", "drift", "nitro"
##    (mesmos nomes do main); câmera/farol/pausa têm sinais próprios e
##    disparam no toque (pressed), sem evento de soltar;
##  - rpm aceita 0..1, 0..8 (x1000) ou 0..8000; boost/nitro aceitam
##    0..1 ou 0..100; gear: -1 = R, 0 = N, 1.. = marcha;
##  - heading em radianos, 0 = norte (-Z), frente = (-sin(h), -cos(h))
##    no plano XZ — mesma convenção do main;
##  - minimapa norte para cima, carro no centro, checkpoint preso à borda
##    quando fora do alcance.

## Botão de direção tocado/solto (left/right/gas/brake/drift/nitro).
signal touch_input(action: String, pressed: bool)
signal pause_requested
signal camera_requested
signal light_requested

# ------------------------------------------------------------------ ajustes
## Raio do mundo (m) mostrado do centro à borda do minimapa.
@export var minimap_world_radius: float = 130.0
## RPM máximo do conta-giros (fundo de escala).
@export var max_rpm: float = 8000.0
## Velocidade máxima (km/h) do velocímetro (fundo de escala).
@export var max_kmh: float = 260.0

const COL_PANEL := Color(0.015, 0.06, 0.14, 0.82)
const COL_NEON := Color(0.15, 0.85, 1.0)
const COL_NEON_DIM := Color(0.35, 0.65, 0.95, 0.8)
const COL_TEXT := Color(0.92, 0.97, 1.0)
const COL_ORANGE := Color(1.0, 0.55, 0.12)
const COL_RED := Color(1.0, 0.28, 0.25)
const COL_YELLOW := Color(1.0, 0.85, 0.3)

const DRIVE_ACTIONS: Array[String] = ["left", "right", "gas", "brake", "drift", "nitro"]
const BUTTON_TEXTURE_SIZE: int = 128


# --------------------------------------------------------------- minimapa
class MinimapControl:
	extends Control
	var car_pos: Vector2 = Vector2.ZERO # XZ do carro
	var heading: float = 0.0
	var checkpoint: Vector2 = Vector2.INF # XZ; INF = sem checkpoint
	var traffic: Array = [] # Array de Vector2 (XZ) ou Vector3
	var world_radius: float = 130.0

	func _draw() -> void:
		var c: Vector2 = size * 0.5
		var r: float = minf(size.x, size.y) * 0.485
		if r < 20.0:
			return
		draw_circle(c, r, Color(0.015, 0.06, 0.14, 0.85))
		var scale: float = r / maxf(world_radius, 1.0)

		# Grade de ruas (quarteirões de 24 m) rolando com o carro, recortada
		# ao círculo desenhando só o trecho dentro do raio em cada linha.
		var block: float = 24.0 # ruas da cidade a cada 24 m
		var grid_col := Color(0.45, 0.65, 0.9, 0.4)
		var start_x: float = floorf((car_pos.x - world_radius) / block) * block
		var x: float = start_x
		while x <= car_pos.x + world_radius:
			var dx: float = (x - car_pos.x) * scale
			var half: float = sqrt(maxf(r * r - dx * dx, 0.0))
			if half > 2.0:
				draw_line(c + Vector2(dx, -half), c + Vector2(dx, half), grid_col, 2.0)
			x += block
		var start_y: float = floorf((car_pos.y - world_radius) / block) * block
		var y: float = start_y
		while y <= car_pos.y + world_radius:
			var dy: float = (y - car_pos.y) * scale
			var half2: float = sqrt(maxf(r * r - dy * dy, 0.0))
			if half2 > 2.0:
				draw_line(c + Vector2(-half2, dy), c + Vector2(half2, dy), grid_col, 2.0)
			y += block

		# Tráfego.
		for item: Variant in traffic:
			var p: Vector2
			if item is Vector3:
				var v3: Vector3 = item
				p = Vector2(v3.x, v3.z)
			elif item is Vector2:
				p = item
			else:
				continue
			var tp: Vector2 = c + (p - car_pos) * scale
			if tp.distance_to(c) < r - 6.0:
				draw_circle(tp, 4.0, Color(1.0, 0.85, 0.3, 0.95))

		# Checkpoint (preso à borda quando longe, pulsando).
		if checkpoint.is_finite():
			var cp: Vector2 = c + (checkpoint - car_pos) * scale
			var d: float = cp.distance_to(c)
			if d > r - 12.0:
				cp = c + (cp - c) / maxf(d, 0.001) * (r - 12.0)
			var pulse: float = 1.0 + sin(float(Time.get_ticks_msec()) * 0.006) * 0.25
			draw_circle(cp, 8.0 * pulse, Color(1.0, 0.55, 0.12, 0.35))
			draw_circle(cp, 6.0, Color(1.0, 0.55, 0.12))
			draw_arc(cp, 6.0, 0.0, TAU, 24, Color.WHITE, 2.0)

		# Seta do carro (frente = (-sin(h), -cos(h)), convenção do main).
		var fwd := Vector2(-sin(heading), -cos(heading))
		var right := Vector2(-fwd.y, fwd.x)
		var arrow := PackedVector2Array([
			c + fwd * 17.0,
			c - fwd * 11.0 + right * 10.0,
			c - fwd * 5.0,
			c - fwd * 11.0 - right * 10.0,
		])
		draw_colored_polygon(arrow, Color(0.15, 0.85, 1.0))
		draw_polyline(PackedVector2Array([arrow[0], arrow[1], arrow[2], arrow[3], arrow[0]]),
				Color(0.9, 0.98, 1.0), 2.0)

		# Moldura neon + norte.
		draw_arc(c, r, 0.0, TAU, 72, Color(0.15, 0.85, 1.0, 0.95), 3.5)
		draw_arc(c, r - 5.0, 0.0, TAU, 72, Color(0.35, 0.65, 0.95, 0.35), 1.5)
		var font: Font = get_theme_default_font()
		draw_string(font, c + Vector2(-7.0, -r + 24.0), "N",
				HORIZONTAL_ALIGNMENT_LEFT, -1, 22, Color(0.92, 0.97, 1.0))


# ------------------------------------------------------------ conta-giros
class GaugeControl:
	extends Control
	var kmh: float = 0.0
	var rpm_frac: float = 0.0 # 0..1
	var gear: int = 1
	var boost_frac: float = 0.0 # 0..1
	var nitro_frac: float = 0.0 # 0..1
	var max_kmh: float = 260.0

	func _draw() -> void:
		var w: float = size.x
		var c := Vector2(w * 0.5, size.y * 0.46)
		var r: float = minf(w, size.y * 0.92) * 0.47
		if r < 30.0:
			return
		draw_circle(c, r, Color(0.01, 0.045, 0.1, 0.88))
		draw_arc(c, r, 0.0, TAU, 72, Color(0.15, 0.85, 1.0, 0.9), 3.5)

		# Arco do RPM (135°..405°, zona vermelha no fim) + preenchimento.
		var start: float = deg_to_rad(135.0)
		var sweep: float = deg_to_rad(270.0)
		draw_arc(c, r - 9.0, start, start + sweep, 64, Color(0.3, 0.5, 0.75, 0.45), 7.0)
		draw_arc(c, r - 9.0, start + sweep * 0.82, start + sweep, 16, Color(1.0, 0.28, 0.25, 0.8), 7.0)
		if rpm_frac > 0.005:
			var col: Color = Color(1.0, 0.35, 0.2) if rpm_frac > 0.82 else Color(0.15, 0.85, 1.0)
			draw_arc(c, r - 9.0, start, start + sweep * clampf(rpm_frac, 0.0, 1.0), 48, col, 7.0)

		# Traços da velocidade a cada 20 km/h.
		var font: Font = get_theme_default_font()
		var steps: int = int(max_kmh / 20.0)
		for i: int in steps + 1:
			var frac: float = float(i) / float(maxi(steps, 1))
			var a: float = start + sweep * frac
			var dir := Vector2(cos(a), sin(a))
			var major: bool = i % 2 == 0
			draw_line(c + dir * (r - (24.0 if major else 19.0)), c + dir * (r - 15.0),
					Color(0.8, 0.92, 1.0, 0.9), 2.5 if major else 1.5)
			if major:
				var label: String = str(i * 20)
				var ts: Vector2 = font.get_string_size(label, HORIZONTAL_ALIGNMENT_LEFT, -1, 15)
				draw_string(font, c + dir * (r - 36.0) - Vector2(ts.x * 0.5, -5.0), label,
						HORIZONTAL_ALIGNMENT_LEFT, -1, 15, Color(0.75, 0.88, 1.0, 0.95))

		# Ponteiro da velocidade.
		var na: float = start + sweep * clampf(kmh / maxf(max_kmh, 1.0), 0.0, 1.0)
		var ndir := Vector2(cos(na), sin(na))
		draw_line(c - ndir * 12.0, c + ndir * (r - 26.0), Color(1.0, 0.55, 0.12), 5.0)
		draw_circle(c, 10.0, Color(0.08, 0.2, 0.38))
		draw_arc(c, 10.0, 0.0, TAU, 32, Color(0.15, 0.85, 1.0), 2.5)

		# Velocidade digital + marcha.
		var kmh_text: String = str(int(roundf(kmh)))
		var kmh_size: int = int(r * 0.42)
		var kts: Vector2 = font.get_string_size(kmh_text, HORIZONTAL_ALIGNMENT_LEFT, -1, kmh_size)
		draw_string(font, c + Vector2(-kts.x * 0.5, r * 0.52), kmh_text,
				HORIZONTAL_ALIGNMENT_LEFT, -1, kmh_size, Color.WHITE)
		draw_string(font, c + Vector2(-24.0, r * 0.52 + 20.0), "km/h",
				HORIZONTAL_ALIGNMENT_LEFT, -1, 16, Color(0.65, 0.85, 1.0))
		var gear_text: String = "R" if gear < 0 else ("N" if gear == 0 else str(gear))
		var gear_size: int = 52 if gear < 0 else 34 # R grande e vermelho na ré
		var gear_color: Color = Color(1.0, 0.22, 0.18) if gear < 0 else Color(1.0, 0.85, 0.3)
		var gts: Vector2 = font.get_string_size(gear_text, HORIZONTAL_ALIGNMENT_LEFT, -1, gear_size)
		draw_string(font, c + Vector2(-gts.x * 0.5, -r * 0.28), gear_text,
				HORIZONTAL_ALIGNMENT_LEFT, -1, gear_size, gear_color)

		# Barras de boost (laranja) e nitro (ciano) sob o mostrador.
		var bar_w: float = w * 0.86
		var bar_x: float = (w - bar_w) * 0.5
		var bar_y: float = size.y - 34.0
		_draw_bar(bar_x, bar_y, bar_w, 11.0, boost_frac, Color(1.0, 0.55, 0.12), "BOOST")
		_draw_bar(bar_x, bar_y + 17.0, bar_w, 11.0, nitro_frac, Color(0.15, 0.85, 1.0), "NITRO")

	func _draw_bar(x: float, y: float, w: float, h: float, frac: float, col: Color, label: String) -> void:
		draw_rect(Rect2(x, y, w, h), Color(0.05, 0.12, 0.24, 0.85))
		var filled: float = w * clampf(frac, 0.0, 1.0)
		if filled > 1.0:
			draw_rect(Rect2(x, y, filled, h), col)
		draw_rect(Rect2(x, y, w, h), Color(0.5, 0.75, 1.0, 0.6), false, 1.0)
		var font: Font = get_theme_default_font()
		draw_string(font, Vector2(x + 3.0, y + h - 1.0), label,
				HORIZONTAL_ALIGNMENT_LEFT, -1, 13, Color(0.9, 0.96, 1.0, 0.95))


# ------------------------------------------------------------------- interno
var _built: bool = false
var _drive_visible: bool = true
var _root: Control
var _minimap: MinimapControl
var _gauge: GaugeControl
var _drift_label: Label
var _race_label: Label
var _popup_label: Label
var _buttons: Dictionary = {} # action -> TextureRect (só visual)
var _button_labels: Dictionary = {} # action -> Label
var _button_rects: Dictionary = {} # action -> Rect2 (último layout)
var _pressed: Dictionary = {} # action -> bool
var _touch_owner: Dictionary = {} # index do dedo -> action (multi-touch real)
var _action_touch_count: Dictionary = {} # action -> quantos dedos segurando
var _texture_cache: Dictionary = {}

var _drift_anim_time: float = 0.0
var _popup_time_left: float = 0.0
var _minimap_dirty: bool = false
var _gauge_dirty: bool = false
var _last_minimap_redraw_msec: int = 0
var _last_gauge_redraw_msec: int = 0


func _ready() -> void:
	layer = 10
	_ensure_built()
	get_tree().root.size_changed.connect(_layout)
	_layout()
	_apply_visibility()


func _process(delta: float) -> void:
	if not _drive_visible or not _built:
		return
	# Animação do texto de drift (pulso de escala).
	if _drift_label.visible:
		_drift_anim_time += delta
		var s: float = 1.0 + sin(_drift_anim_time * 7.0) * 0.06
		_drift_label.scale = Vector2(s, s)
	# Popup com fade-out no fim.
	if _popup_time_left > 0.0:
		_popup_time_left -= delta
		var a: float = clampf(_popup_time_left / 0.5, 0.0, 1.0)
		_popup_label.modulate.a = a
		if _popup_time_left <= 0.0:
			_popup_label.visible = false
	# Flush dos redesenhos com throttle (minimapa 20 Hz, mostrador 30 Hz).
	var now: int = Time.get_ticks_msec()
	if _minimap_dirty and now - _last_minimap_redraw_msec >= 50:
		_minimap_dirty = false
		_last_minimap_redraw_msec = now
		_minimap.queue_redraw()
	if _gauge_dirty and now - _last_gauge_redraw_msec >= 33:
		_gauge_dirty = false
		_last_gauge_redraw_msec = now
		_gauge.queue_redraw()


# ---------------------------------------------------------------------- API
## Mostra/esconde o HUD de direção. Escondido não bloqueia o lobby/garagem
## (botões invisíveis não recebem toque; controles ignoram o mouse) e solta
## qualquer botão segurado para o carro não ficar acelerando sozinho.
func set_drive_visible(v: bool) -> void:
	_ensure_built()
	if _drive_visible == v:
		_apply_visibility()
		return
	_drive_visible = v
	if not v:
		_release_all_touches()
	_apply_visibility()
	if v:
		_layout()


func is_drive_visible() -> bool:
	return _drive_visible


## Telemetria do mostrador. rpm: 0..1, 0..8 (x1000) ou 0..8000.
## boost/nitro: 0..1 ou 0..100. gear: -1 R, 0 N, 1.. marcha.
func update_telemetry(kmh: float, rpm: float, gear: int, boost: float, nitro: float) -> void:
	_ensure_built()
	_gauge.kmh = maxf(kmh, 0.0)
	_gauge.max_kmh = max_kmh
	if rpm <= 1.5:
		_gauge.rpm_frac = clampf(rpm, 0.0, 1.0)
	elif rpm <= 12.0:
		_gauge.rpm_frac = clampf(rpm * 1000.0 / maxf(max_rpm, 1.0), 0.0, 1.0)
	else:
		_gauge.rpm_frac = clampf(rpm / maxf(max_rpm, 1.0), 0.0, 1.0)
	_gauge.gear = gear
	_gauge.boost_frac = _as_fraction(boost)
	_gauge.nitro_frac = _as_fraction(nitro)
	_gauge_dirty = true


## Minimapa: posições em XZ (Vector2(x, z)); tráfego Array de Vector2/Vector3.
## checkpoint Vector2.INF esconde o marcador.
func update_minimap(car_pos: Vector2, heading: float, checkpoint: Vector2, traffic_positions: Array) -> void:
	_ensure_built()
	_minimap.car_pos = car_pos
	_minimap.heading = heading
	_minimap.checkpoint = checkpoint
	_minimap.traffic = traffic_positions
	_minimap.world_radius = minimap_world_radius
	_minimap_dirty = true


## Texto de drift animado (ex.: "DRIFT +1.250"). Vazio esconde.
func set_drift_text(text: String) -> void:
	_ensure_built()
	if text == _drift_label.text and _drift_label.visible == (not text.is_empty()):
		return # mesmo texto: nao redesenha o label todo frame
	if text.is_empty():
		_drift_label.visible = false
		return
	if not _drift_label.visible:
		_drift_anim_time = 0.0
	_drift_label.text = text
	_drift_label.visible = true


## Texto de corrida no topo (ex.: "Volta 2/3 · 01:23.4"). Vazio esconde.
func set_race_text(text: String) -> void:
	_ensure_built()
	if text == _race_label.text and _race_label.visible == (not text.is_empty()):
		return
	_race_label.text = text
	_race_label.visible = not text.is_empty()


## Aviso rápido no centro da tela (some sozinho em ~2,2 s).
func show_popup(text: String) -> void:
	_ensure_built()
	if text.is_empty():
		_popup_label.visible = false
		_popup_time_left = 0.0
		return
	_popup_label.text = text
	_popup_label.modulate.a = 1.0
	_popup_label.visible = true
	_popup_time_left = 2.2


# ------------------------------------------------------------------ construção
func _ensure_built() -> void:
	if _built:
		return
	_built = true

	_root = Control.new()
	_root.name = "HudRoot"
	_root.set_anchors_preset(Control.PRESET_FULL_RECT)
	_root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_root)

	_minimap = MinimapControl.new()
	_minimap.name = "Minimap"
	_minimap.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_root.add_child(_minimap)

	_gauge = GaugeControl.new()
	_gauge.name = "Gauge"
	_gauge.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_root.add_child(_gauge)

	_race_label = _make_label(30, COL_TEXT)
	_race_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_race_label.visible = false
	_root.add_child(_race_label)

	_drift_label = _make_label(44, COL_NEON)
	_drift_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_drift_label.visible = false
	_root.add_child(_drift_label)

	_popup_label = _make_label(36, COL_YELLOW)
	_popup_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_popup_label.visible = false
	_root.add_child(_popup_label)

	# Botões: ação, texto, cor de preenchimento, cor da borda.
	_make_button("left", "<", Color(0.04, 0.14, 0.3, 0.62), COL_NEON)
	_make_button("right", ">", Color(0.04, 0.14, 0.3, 0.62), COL_NEON)
	_make_button("gas", "GAS", Color(0.05, 0.3, 0.16, 0.66), Color(0.3, 1.0, 0.55))
	_make_button("brake", "FREIO", Color(0.32, 0.07, 0.09, 0.66), COL_RED)
	_make_button("drift", "DRIFT", Color(0.2, 0.1, 0.34, 0.66), Color(0.75, 0.5, 1.0))
	_make_button("nitro", "NITRO", Color(0.04, 0.2, 0.36, 0.66), COL_NEON)
	_make_button("camera", "CAM", Color(0.04, 0.14, 0.3, 0.6), COL_NEON_DIM)
	_make_button("light", "FAROL", Color(0.3, 0.24, 0.05, 0.6), COL_YELLOW)
	_make_button("pause", "II", Color(0.04, 0.14, 0.3, 0.6), COL_NEON_DIM)


func _make_label(font_size: int, color: Color) -> Label:
	var label := Label.new()
	label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	label.add_theme_font_size_override("font_size", font_size)
	label.add_theme_color_override("font_color", color)
	label.add_theme_color_override("font_outline_color", Color(0.01, 0.04, 0.1, 0.95))
	label.add_theme_constant_override("outline_size", 10)
	var style := StyleBoxFlat.new()
	style.bg_color = Color(0.015, 0.06, 0.14, 0.55)
	style.corner_radius_top_left = 14
	style.corner_radius_top_right = 14
	style.corner_radius_bottom_left = 14
	style.corner_radius_bottom_right = 14
	style.content_margin_left = 18.0
	style.content_margin_right = 18.0
	style.content_margin_top = 6.0
	style.content_margin_bottom = 6.0
	label.add_theme_stylebox_override("normal", style)
	return label


func _make_button(action: String, text: String, fill: Color, border: Color) -> void:
	# Só visual: quem lê o toque é o rastreador multi-touch em _input.
	var button := TextureRect.new()
	button.name = "Btn_" + action
	button.texture = _button_texture(fill, border, false)
	button.set_meta("texture_normal", button.texture)
	button.set_meta("texture_pressed", _button_texture(fill.lightened(0.35), border.lightened(0.3), true))
	button.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	button.stretch_mode = TextureRect.STRETCH_SCALE
	button.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_root.add_child(button)
	_buttons[action] = button
	_pressed[action] = false
	_action_touch_count[action] = 0

	var label := Label.new()
	label.name = "Lbl_" + action
	label.text = text
	label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	label.add_theme_color_override("font_color", COL_TEXT)
	label.add_theme_color_override("font_outline_color", Color(0.01, 0.04, 0.1, 0.95))
	label.add_theme_constant_override("outline_size", 8)
	_root.add_child(label)
	_button_labels[action] = label


## Textura do botão gerada em código: retângulo arredondado translúcido
## com borda neon (SDF por pixel, uma vez por cor — fica em cache).
func _button_texture(fill: Color, border: Color, pressed_state: bool) -> ImageTexture:
	var key: String = "%s|%s|%s" % [fill.to_html(), border.to_html(), str(pressed_state)]
	if _texture_cache.has(key):
		return _texture_cache[key]
	var size: int = BUTTON_TEXTURE_SIZE
	var img := Image.create(size, size, false, Image.FORMAT_RGBA8)
	var half: float = size * 0.5
	var corner: float = size * 0.2
	var border_w: float = size * 0.035
	for y: int in size:
		for x: int in size:
			# Distância assinada ao retângulo arredondado (SDF).
			var px: float = absf(float(x) - half + 0.5) - (half - corner - 4.0)
			var py: float = absf(float(y) - half + 0.5) - (half - corner - 4.0)
			var outside: float = Vector2(maxf(px, 0.0), maxf(py, 0.0)).length()
			var inside: float = minf(maxf(px, py), 0.0)
			var dist: float = outside + inside - corner
			if dist > 1.0:
				img.set_pixel(x, y, Color(0, 0, 0, 0))
			elif dist > -border_w:
				var a: float = clampf(1.0 - dist, 0.0, 1.0)
				img.set_pixel(x, y, Color(border.r, border.g, border.b, border.a * a))
			else:
				img.set_pixel(x, y, fill)
	var texture := ImageTexture.create_from_image(img)
	_texture_cache[key] = texture
	return texture


# --------------------------------------------------------------------- layout
func _layout() -> void:
	if not _built:
		return
	var viewport_size: Vector2 = get_viewport().get_visible_rect().size if is_inside_tree() else Vector2(1920, 1080)
	var w: float = viewport_size.x
	var h: float = viewport_size.y
	if w < 50.0 or h < 50.0:
		return
	var u: float = clampf(minf(w, h) / 540.0, 0.72, 1.5) # unidade de escala
	var safe: Vector4 = _safe_margins(viewport_size) # esquerda, topo, direita, baixo
	var margin: float = maxf(14.0 * u, 10.0)
	var left: float = margin + safe.x
	var top: float = margin + safe.y
	var right: float = w - margin - safe.z
	var bottom: float = h - margin - safe.w
	var gap: float = 14.0 * u

	# Minimapa no canto superior esquerdo.
	var map_size: float = clampf(minf(w, h) * 0.34, 150.0, 300.0)
	_minimap.position = Vector2(left, top)
	_minimap.size = Vector2(map_size, map_size)
	_minimap.queue_redraw()

	# Texto de corrida no topo, centralizado.
	_race_label.position = Vector2(w * 0.24, top + 96.0 * u)
	_race_label.size = Vector2(w * 0.52, 52.0 * u)
	_race_label.add_theme_font_size_override("font_size", int(30.0 * u))

	# Drift abaixo do texto de corrida; popup no centro.
	_drift_label.position = Vector2(w * 0.27, top + 156.0 * u)
	_drift_label.size = Vector2(w * 0.46, 64.0 * u)
	_drift_label.pivot_offset = _drift_label.size * 0.5
	_drift_label.add_theme_font_size_override("font_size", int(44.0 * u))
	_popup_label.position = Vector2(w * 0.22, h * 0.38)
	_popup_label.size = Vector2(w * 0.56, 60.0 * u)
	_popup_label.add_theme_font_size_override("font_size", int(36.0 * u))

	# Pausa/câmera/farol no canto superior direito.
	var small: float = 64.0 * u
	var pause_rect := Rect2(right - small, top, small, small)
	var camera_rect := Rect2(pause_rect.position.x - gap - small, top, small, small)
	var light_rect := Rect2(camera_rect.position.x - gap - small * 1.25, top, small * 1.25, small)
	_place_button("pause", pause_rect, int(26.0 * u))
	_place_button("camera", camera_rect, int(20.0 * u))
	_place_button("light", light_rect, int(18.0 * u))

	# Setas no canto inferior esquerdo.
	var arrow: float = 118.0 * u
	var arrow_y: float = bottom - arrow
	_place_button("left", Rect2(left, arrow_y, arrow, arrow), int(46.0 * u))
	_place_button("right", Rect2(left + arrow + gap, arrow_y, arrow, arrow), int(46.0 * u))

	# Pedais no canto inferior direito: GAS alto, FREIO ao lado,
	# NITRO/DRIFT na fileira acima.
	var gas_w: float = 124.0 * u
	var gas_h: float = 172.0 * u
	var brake_w: float = 116.0 * u
	var brake_h: float = 140.0 * u
	var gas_rect := Rect2(right - gas_w, bottom - gas_h, gas_w, gas_h)
	var brake_rect := Rect2(gas_rect.position.x - gap - brake_w, bottom - brake_h, brake_w, brake_h)
	_place_button("gas", gas_rect, int(30.0 * u))
	_place_button("brake", brake_rect, int(24.0 * u))
	var row_h: float = 84.0 * u
	var row_y: float = gas_rect.position.y - gap - row_h
	_place_button("nitro", Rect2(gas_rect.position.x, row_y, gas_w, row_h), int(24.0 * u))
	_place_button("drift", Rect2(brake_rect.position.x, row_y, brake_w, row_h), int(24.0 * u))

	# Conta-giros acima dos pedais, alinhado à direita.
	var gauge_size: float = clampf(minf(w, h) * 0.4, 190.0, 330.0)
	var gauge_y: float = row_y - gap - gauge_size * 0.98
	# Em telas baixas, encolhe o mostrador em vez de invadir o topo.
	if gauge_y < top + small + gap:
		gauge_size = maxf(row_y - gap - (top + small + gap), 150.0)
		gauge_y = row_y - gap - gauge_size * 0.98
	_gauge.position = Vector2(right - gauge_size, gauge_y)
	_gauge.size = Vector2(gauge_size, gauge_size * 0.98)
	_gauge.queue_redraw()


func _place_button(action: String, rect: Rect2, font_size: int) -> void:
	_button_rects[action] = rect
	var button: TextureRect = _buttons[action]
	button.position = rect.position
	button.size = rect.size
	var label: Label = _button_labels[action]
	label.position = rect.position
	label.size = rect.size
	label.add_theme_font_size_override("font_size", font_size)


## Margens da safe area aproximadas em coordenadas do viewport
## (DisplayServer devolve em pixels da tela; converte pela razão).
func _safe_margins(viewport_size: Vector2) -> Vector4:
	if DisplayServer.get_name() == "headless":
		return Vector4.ZERO
	var safe: Rect2i = DisplayServer.get_display_safe_area()
	var window: Vector2i = DisplayServer.window_get_size()
	if window.x <= 0 or window.y <= 0 or safe.size.x <= 0:
		return Vector4(0, 0, 0, 0)
	var sx: float = viewport_size.x / float(window.x)
	var sy: float = viewport_size.y / float(window.y)
	return Vector4(
		clampf(float(safe.position.x) * sx, 0.0, 90.0),
		clampf(float(safe.position.y) * sy, 0.0, 60.0),
		clampf(float(window.x - safe.end.x) * sx, 0.0, 90.0),
		clampf(float(window.y - safe.end.y) * sy, 0.0, 60.0))


func _apply_visibility() -> void:
	if not _built:
		return
	visible = _drive_visible
	_root.visible = _drive_visible
	for action: String in _buttons.keys():
		(_buttons[action] as TextureRect).visible = _drive_visible
		(_button_labels[action] as Label).visible = _drive_visible


# ------------------------------------------------------- multi-touch próprio
## Ordem de prioridade do hit-test (botões pequenos primeiro).
const HIT_ORDER: Array[String] = ["pause", "camera", "light", "drift", "nitro", "brake", "gas", "left", "right"]
## Folga (px do viewport) ao redor de cada botão para o dedo não precisar
## acertar o desenho exato.
const HIT_PADDING: float = 12.0
## Se o dedo arrastar para longe do botão (além desta folga extra), solta.
const DRAG_RELEASE_MARGIN: float = 56.0


func _input(event: InputEvent) -> void:
	if not _built:
		return
	if event is InputEventScreenTouch:
		var touch := event as InputEventScreenTouch
		if touch.pressed and _drive_visible:
			# Index reutilizado sem release (cancel perdido): solta o dono
			# antigo antes, senao a contagem dele fica presa p/ sempre.
			_release_touch(touch.index)
			var action: String = _hit_action(touch.position)
			if action != "":
				_touch_owner[touch.index] = action
				_press_action(action)
		else:
			_release_touch(touch.index)
	elif event is InputEventScreenDrag and _drive_visible:
		var drag := event as InputEventScreenDrag
		var current: String = String(_touch_owner.get(drag.index, ""))
		var action: String = _hit_action(drag.position)
		if action != "" and action != current:
			# Deslizou para outro botão de direção: transfere sem soltar o
			# dedo. Arrastar para pausa/camera/farol NAO dispara o botão
			# (dedo escorregando do GAS nao pode pausar o jogo): só solta.
			_release_touch(drag.index)
			if DRIVE_ACTIONS.has(action):
				_touch_owner[drag.index] = action
				_press_action(action)
		elif current != "" and action == "":
			var rect: Rect2 = _button_rects.get(current, Rect2())
			if not rect.grow(HIT_PADDING + DRAG_RELEASE_MARGIN).has_point(drag.position):
				_release_touch(drag.index)


## Solta todos os dedos/botoes (pausa, foto, troca de tela, foco perdido).
## Sem isto a contagem de pausa/camera/farol ficava presa e o botao
## morria nas proximas partidas (HUD intermitente).
func _release_all_touches() -> void:
	_touch_owner.clear()
	for action: String in _action_touch_count.keys():
		_action_touch_count[action] = 0
	for action: String in _pressed.keys():
		if bool(_pressed[action]):
			_pressed[action] = false
			_set_button_feedback(action, false)
			if DRIVE_ACTIONS.has(action):
				touch_input.emit(action, false)


func _notification(what: int) -> void:
	if what == NOTIFICATION_APPLICATION_FOCUS_OUT or what == NOTIFICATION_WM_WINDOW_FOCUS_OUT:
		_release_all_touches()


func _hit_action(pos: Vector2) -> String:
	for action: String in HIT_ORDER:
		var rect: Rect2 = _button_rects.get(action, Rect2())
		if rect.size.x > 0.0 and rect.grow(HIT_PADDING).has_point(pos):
			return action
	return ""


func _press_action(action: String) -> void:
	var count: int = int(_action_touch_count.get(action, 0)) + 1
	_action_touch_count[action] = count
	if count > 1:
		return # outro dedo já segurava: sem emitir de novo
	_pressed[action] = true
	_set_button_feedback(action, true)
	match action:
		"pause":
			pause_requested.emit()
		"camera":
			camera_requested.emit()
		"light":
			light_requested.emit()
		_:
			touch_input.emit(action, true)


func _release_touch(index: int) -> void:
	if not _touch_owner.has(index):
		return
	var action: String = String(_touch_owner[index])
	_touch_owner.erase(index)
	var count: int = maxi(int(_action_touch_count.get(action, 0)) - 1, 0)
	_action_touch_count[action] = count
	if count > 0:
		return # ainda tem dedo segurando este botão
	_pressed[action] = false
	_set_button_feedback(action, false)
	if DRIVE_ACTIONS.has(action):
		touch_input.emit(action, false)


func _set_button_feedback(action: String, is_pressed: bool) -> void:
	var button: TextureRect = _buttons.get(action)
	if button != null:
		button.texture = button.get_meta("texture_pressed" if is_pressed else "texture_normal")
	var label: Label = _button_labels.get(action)
	if label != null:
		label.modulate = Color(1.35, 1.35, 1.35) if is_pressed else Color.WHITE


func _as_fraction(value: float) -> float:
	if value > 1.5:
		return clampf(value / 100.0, 0.0, 1.0)
	return clampf(value, 0.0, 1.0)
