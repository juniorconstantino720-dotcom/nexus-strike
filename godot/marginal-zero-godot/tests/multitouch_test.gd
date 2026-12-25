extends Node
## QA multi-touch do HUD: simula 5 dedos simultâneos (gas+left+drift+nitro+
## brake), deslize esquerda->direita sem soltar e soltar um dedo sem afetar
## os outros. Rodar: godot --headless --path . res://tests/multitouch_test.tscn
## Sai com código 0 se passar, 1 se falhar.

var _events: Array = []
var _failures: Array[String] = []


func _ready() -> void:
	var hud: MobileRacingHud = MobileRacingHud.new()
	add_child(hud)
	await get_tree().process_frame
	await get_tree().process_frame
	hud.set_drive_visible(true)
	hud._layout()
	hud.touch_input.connect(func(action: String, pressed: bool) -> void:
		_events.append(action + ":" + str(pressed)))

	var rects: Dictionary = hud._button_rects
	# 5 dedos ao mesmo tempo, um em cada controle.
	var plan := {0: "gas", 1: "left", 2: "drift", 3: "nitro", 4: "brake"}
	for index: int in plan:
		_touch(hud, index, (rects[plan[index]] as Rect2).get_center(), true)
	for action: String in plan.values():
		_check(bool(hud._pressed.get(action, false)), action + " pressionado com 5 dedos")
	_check(hud._touch_owner.size() == 5, "5 dedos rastreados por index")

	# Deslizar o dedo da esquerda para a direita sem soltar.
	_drag(hud, 1, (rects["right"] as Rect2).get_center())
	_check(bool(hud._pressed.get("right", false)), "right apos deslize")
	_check(not bool(hud._pressed.get("left", false)), "left solto apos deslize")
	_check(bool(hud._pressed.get("gas", false)), "gas continua apos deslize")

	# Soltar o GAS nao afeta drift/nitro/freio/direcao.
	_touch(hud, 0, (rects["gas"] as Rect2).get_center(), false)
	_check(not bool(hud._pressed.get("gas", false)), "gas solto")
	for action: String in ["right", "drift", "nitro", "brake"]:
		_check(bool(hud._pressed.get(action, false)), action + " continua apos soltar gas")

	# Segundo dedo no mesmo botao: soltar um nao solta o botao.
	_touch(hud, 5, (rects["drift"] as Rect2).get_center(), true)
	_touch(hud, 2, (rects["drift"] as Rect2).get_center(), false)
	_check(bool(hud._pressed.get("drift", false)), "drift segurado pelo 2o dedo")

	# Esconder HUD solta tudo.
	hud.set_drive_visible(false)
	_check(hud._touch_owner.is_empty(), "sem dedos apos esconder HUD")
	for action: String in MobileRacingHud.DRIVE_ACTIONS:
		_check(not bool(hud._pressed.get(action, false)), action + " solto ao esconder")

	# Transicoes: pausar com dedo ainda na tela, esconder (lobby/foto),
	# soltar escondido, voltar e apertar pausa/camera/farol/gas de novo.
	var pause_count := [0]
	hud.pause_requested.connect(func() -> void: pause_count[0] += 1)
	hud.set_drive_visible(true)
	hud._layout()
	rects = hud._button_rects
	_touch(hud, 7, (rects["pause"] as Rect2).get_center(), true)
	_check(pause_count[0] == 1, "pausa emite na 1a vez")
	hud.set_drive_visible(false) # lobby abriu com o dedo ainda na tela
	_touch(hud, 7, (rects["pause"] as Rect2).get_center(), false) # solta escondido
	hud.set_drive_visible(true)
	hud._layout()
	rects = hud._button_rects
	_touch(hud, 7, (rects["pause"] as Rect2).get_center(), true)
	_check(pause_count[0] == 2, "pausa emite de novo apos transicao")
	_touch(hud, 7, (rects["pause"] as Rect2).get_center(), false)
	for action: String in ["camera", "light", "gas", "left"]:
		_touch(hud, 8, (rects[action] as Rect2).get_center(), true)
		_check(bool(hud._pressed.get(action, false)), action + " responde apos transicao")
		hud.set_drive_visible(false)
		_touch(hud, 8, (rects[action] as Rect2).get_center(), false)
		hud.set_drive_visible(true)
		hud._layout()
		rects = hud._button_rects
		_touch(hud, 8, (rects[action] as Rect2).get_center(), true)
		_check(bool(hud._pressed.get(action, false)), action + " responde na 2a partida")
		_touch(hud, 8, (rects[action] as Rect2).get_center(), false)

	# Arrastar o dedo do GAS ate a PAUSA nao pode pausar (dedo escorregando).
	hud.set_drive_visible(true)
	hud._layout()
	rects = hud._button_rects
	var pauses_before: int = pause_count[0]
	_touch(hud, 9, (rects["gas"] as Rect2).get_center(), true)
	_drag(hud, 9, (rects["pause"] as Rect2).get_center())
	_check(pause_count[0] == pauses_before, "arrastar GAS->PAUSA nao pausa")
	_check(not bool(hud._pressed.get("gas", false)), "gas solto ao arrastar p/ pausa")
	_touch(hud, 9, (rects["pause"] as Rect2).get_center(), false)

	# Index reutilizado sem release nao deixa botao preso.
	_touch(hud, 10, (rects["gas"] as Rect2).get_center(), true)
	_touch(hud, 10, (rects["brake"] as Rect2).get_center(), true)
	_check(not bool(hud._pressed.get("gas", false)), "index reutilizado solta o gas")
	_check(bool(hud._pressed.get("brake", false)), "index reutilizado aperta o freio")
	_touch(hud, 10, (rects["brake"] as Rect2).get_center(), false)
	_check(not bool(hud._pressed.get("brake", false)), "freio solto no fim")

	print("EVENTOS: ", _events)
	if _failures.is_empty():
		print("MULTITOUCH QA: PASS")
		get_tree().quit(0)
	else:
		for f: String in _failures:
			printerr("FALHOU: ", f)
		print("MULTITOUCH QA: FAIL")
		get_tree().quit(1)


func _touch(hud: MobileRacingHud, index: int, pos: Vector2, pressed: bool) -> void:
	var ev := InputEventScreenTouch.new()
	ev.index = index
	ev.position = pos
	ev.pressed = pressed
	hud._input(ev)


func _drag(hud: MobileRacingHud, index: int, pos: Vector2) -> void:
	var ev := InputEventScreenDrag.new()
	ev.index = index
	ev.position = pos
	hud._input(ev)


func _check(cond: bool, label: String) -> void:
	if cond:
		print("ok - ", label)
	else:
		_failures.append(label)
