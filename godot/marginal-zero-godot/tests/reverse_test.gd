extends Node3D
## QA: freio para (segurar nao engata re), soltar e apertar de novo = R.
var car: CarPhysicsController
var phase := 0
var t := 0.0
var ok := true

func _ready() -> void:
	var body := StaticBody3D.new()
	body.collision_layer = 1
	body.collision_mask = 0
	var shape := CollisionShape3D.new()
	var box := BoxShape3D.new()
	box.size = Vector3(300, 0.12, 300)
	shape.shape = box
	shape.position = Vector3(0, -0.06, 0)
	body.add_child(shape)
	add_child(body)
	car = CarPhysicsController.new()
	car.position = Vector3(0, 0.14, 0)
	car.collision_layer = 2
	car.collision_mask = 1
	add_child(car)

func _check(cond: bool, msg: String) -> void:
	print(("ok - " if cond else "FALHA - ") + msg)
	if not cond:
		ok = false

func _physics_process(delta: float) -> void:
	t += delta
	match phase:
		0: # acelera
			car.set_inputs(1, 0, 0, false, false)
			if t > 2.5:
				_check(car.speed_kmh > 25.0, "acelerou %.0f km/h" % car.speed_kmh)
				phase = 1; t = 0.0
		1: # freio segurado: para sem engatar re
			car.set_inputs(0, 1, 0, false, false)
			if t > 3.0:
				_check(absf(car.forward_speed) < 0.6, "parou no freio %.2f m/s" % car.forward_speed)
				_check(car.gear >= 1, "segurar freio nao engata re (gear=%d)" % car.gear)
				phase = 2; t = 0.0
		2: # solta o pedal
			car.set_inputs(0, 0, 0, false, false)
			if t > 0.6:
				phase = 3; t = 0.0
		3: # segundo toque: re
			car.set_inputs(0, 1, 0, false, false)
			if t > 0.4 and car.gear != -1:
				_check(false, "segundo toque engata R (gear=%d)" % car.gear)
				phase = 4; t = 0.0
			elif t > 2.0:
				_check(car.gear == -1, "marcha R engatada")
				_check(car.forward_speed < -1.5, "andando de re %.2f m/s" % car.forward_speed)
				phase = 4; t = 0.0
		4:
			print("REVERSE QA: " + ("PASS" if ok else "FAIL"))
			get_tree().quit(0 if ok else 1)
