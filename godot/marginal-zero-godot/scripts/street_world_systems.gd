class_name StreetWorldSystems
extends Node3D
## Marginal Zero — sistemas de rua/mundo aberto (Godot 4.8, mobile).
##
## Responsabilidades:
##  - streaming de chunks da cidade por distância (visible + process_mode,
##    com histerese para não piscar perto do jogador);
##  - áreas de evento com Area3D: checkpoints de sprint, zona de drift,
##    radar de velocidade e posto de combustível/reparo;
##  - tráfego em Path3D/Curve3D/PathFollow3D com RayCast3D frontal para
##    frear, orientação suave, rota em loop ou ida/volta (ping-pong).
##
## Uso típico pelo main:
##   var systems := StreetWorldSystems.new()
##   add_child(systems)
##   systems.setup(player, physics)          # physics pode ser o próprio player
##   systems.register_chunk(chunk, centro, raio)
##   systems.create_event_areas(checkpoints, drift_pos, radar_pos, posto_pos)
##   systems.register_traffic_agent(carro_npc, pontos_da_rota, 11.0, true)
##   # depois: ou o main chama update_systems(delta) todo frame físico,
##   # ou este nó se atualiza sozinho no _physics_process (auto_update).
##   # Se o main chamar update_systems(), o _physics_process interno para
##   # de atualizar para não duplicar o passo.
##
## Convenções:
##  - posições passadas à API são globais (este nó deve ficar na origem);
##  - velocidade do tráfego em m/s; velocidade do jogador lida em km/h
##    (método get_speed_kmh()/propriedade speed_kmh do physics, ou derivada
##    da velocidade vetorial);
##  - sinais de área disparam uma vez por entrada (sem duplicar por
##    permanência dentro da área).

## Checkpoint de sprint alcançado (índice na lista passada a create_event_areas).
signal checkpoint_reached(index: int)
## Pontos de drift ganhos no intervalo (~0,25 s). Some ao placar.
signal drift_zone_points(points: float)
## Radar disparou: velocidade medida e recompensa sugerida (moedas).
signal radar_triggered(kmh: float, reward: int)
## Posto usado: combustível cheio e dano zerado.
signal service_station_used

# ------------------------------------------------------------------ ajustes
@export_group("Streaming")
## Distância (m) além da borda do chunk em que ele fica visível/ativo.
@export var view_distance: float = 190.0
## Folga extra (m) antes de esconder um chunk já visível (anti-piscada).
@export var stream_hysteresis: float = 55.0
## Intervalo (s) entre varreduras de streaming.
@export var stream_interval: float = 0.3

@export_group("Eventos")
@export var checkpoint_radius: float = 9.0
@export var drift_zone_radius: float = 38.0
@export var radar_radius: float = 14.0
## Velocidade (km/h) acima da qual o radar dispara.
@export var radar_speed_limit_kmh: float = 80.0
## Tempo (s) mínimo entre disparos do radar.
@export var radar_cooldown: float = 8.0
@export var service_radius: float = 11.0
## Velocidade mínima (km/h) para pontuar drift.
@export var drift_min_kmh: float = 35.0
## Multiplicador geral dos pontos de drift.
@export var drift_points_multiplier: float = 1.0

@export_group("Tráfego")
## Distância (m) do jogador em que agentes de tráfego atualizam/aparecem.
@export var traffic_active_radius: float = 430.0
@export var traffic_accel: float = 3.2 ## m/s² acelerando até a velocidade de cruzeiro.
@export var traffic_brake: float = 9.0 ## m/s² freando por obstáculo à frente.
## Máscara de colisão do RayCast3D frontal dos agentes (corpos).
@export_flags_3d_physics var traffic_ray_mask: int = 3 # mundo (1) + jogador (2)

@export_group("Jogador")
## Se true, atualiza sozinho no _physics_process quando o main não chama
## update_systems(). Desligue se o main já chama update_systems() sempre.
@export var auto_update: bool = true
@export var max_fuel: float = 100.0
## Consumo base de combustível por segundo em movimento (escala com a velocidade).
@export var fuel_consumption: float = 0.22

# ------------------------------------------------------------- estado público
## Combustível atual (0..max_fuel). O main/physics decide o que fazer no zero.
var fuel: float = 100.0
## Dano atual (0 = inteiro, 100 = destruído). Quem aplica dano é o main
## (colisões); o posto zera. Ver add_damage().
var damage: float = 0.0
## Total de pontos de drift acumulados nesta sessão.
var total_drift_points: float = 0.0
## Checkpoint ativo (-1 = nenhum).
var active_checkpoint: int = -1

# ------------------------------------------------------------------- interno
var _player: Node3D = null
var _physics: Node = null
var _physics_props: Dictionary = {} # nomes de propriedades do physics (cache)

var _chunks: Array[Dictionary] = [] # {node, center:Vector3, radius:float, active:bool}
var _stream_timer: float = 0.0

var _events_root: Node3D = null
var _checkpoint_centers: Array[Vector3] = []
var _checkpoint_markers: Array[MeshInstance3D] = []
var _checkpoint_done: Array[bool] = []
var _checkpoint_inside: bool = false

var _drift_center: Vector3 = Vector3.INF
var _drift_inside: bool = false
var _drift_pending_points: float = 0.0
var _drift_emit_timer: float = 0.0

var _radar_pos: Vector3 = Vector3.INF
var _radar_inside: bool = false
var _radar_cooldown_left: float = 0.0

var _service_pos: Vector3 = Vector3.INF
var _service_inside: bool = false

# Agentes: {agent, path, follow, ray, cruise, speed, direction, loop, length, active}
var _traffic: Array[Dictionary] = []
var _traffic_root: Node3D = null

var _since_external_update: float = 999.0
var _pulse_time: float = 0.0

# Materiais compartilhados dos marcadores (criados uma vez, sem alocação no loop).
var _mat_checkpoint_active: StandardMaterial3D
var _mat_checkpoint_idle: StandardMaterial3D
var _mat_drift: StandardMaterial3D
var _mat_radar: StandardMaterial3D
var _mat_service: StandardMaterial3D


func _ready() -> void:
	fuel = clampf(fuel, 0.0, max_fuel)
	_ensure_materials()
	_stream_timer = stream_interval # primeira varredura já no próximo update


func _physics_process(delta: float) -> void:
	_since_external_update += delta
	# Só se atualiza sozinho se o main não estiver chamando update_systems().
	if auto_update and _since_external_update > 0.12:
		_update(delta)


# ---------------------------------------------------------------------- API
## Liga os sistemas ao jogador. `physics` é o nó de onde ler velocidade
## (pode ser o próprio player ou um controlador); pode ser null, aí lê do player.
func setup(player: Node3D, physics: Node) -> void:
	_player = player
	_physics = physics if physics != null else player
	_physics_props.clear()
	if _physics != null:
		for prop: Dictionary in _physics.get_property_list():
			_physics_props[String(prop.get("name", ""))] = true
	_stream_timer = stream_interval # reavalia chunks já no próximo update


## Registra um chunk da cidade para streaming. `center` global, `radius`
## é o raio aproximado do chunk. Chunks perto ficam visíveis e processando;
## longe, somem e param de processar (process_mode desativado).
func register_chunk(chunk: Node3D, center: Vector3, radius: float) -> void:
	if chunk == null:
		return
	for entry: Dictionary in _chunks:
		if entry["node"] == chunk:
			entry["center"] = center
			entry["radius"] = maxf(radius, 1.0)
			return
	_chunks.append({
		"node": chunk,
		"center": center,
		"radius": maxf(radius, 1.0),
		"active": chunk.visible,
	})
	if _player != null:
		_apply_chunk_state(_chunks[_chunks.size() - 1], true)


## Cria (ou recria) as áreas de evento.
## `checkpoints`: Array de Vector3 (aceita Node3D também) na ordem da corrida.
## Passe Vector3.INF em drift_center/radar_pos/service_pos para omitir a área.
func create_event_areas(checkpoints: Array, drift_center: Vector3, radar_pos: Vector3, service_pos: Vector3) -> void:
	_ensure_materials()
	if _events_root != null and is_instance_valid(_events_root):
		_events_root.queue_free()
	_events_root = Node3D.new()
	_events_root.name = "EventAreas"
	add_child(_events_root)

	_checkpoint_centers.clear()
	_checkpoint_markers.clear()
	_checkpoint_done.clear()
	_checkpoint_inside = false
	for item: Variant in checkpoints:
		var pos: Variant = _as_vector3(item)
		if pos == null:
			continue
		var center: Vector3 = pos
		_checkpoint_centers.append(center)
		_checkpoint_done.append(false)
		_checkpoint_markers.append(_make_checkpoint_marker(center, _checkpoint_centers.size()))

	_drift_center = drift_center
	_drift_inside = false
	_drift_pending_points = 0.0
	if drift_center.is_finite():
		# Disco visual menor que o raio de pontuacao (38 m cobria a rua toda).
		_make_area(drift_center, 16.0, _mat_drift, "DriftZone", "DRIFT")

	_radar_pos = radar_pos
	_radar_inside = false
	_radar_cooldown_left = 0.0
	if radar_pos.is_finite():
		_make_area(radar_pos, radar_radius, _mat_radar, "Radar", "RADAR")

	_service_pos = service_pos
	_service_inside = false
	if service_pos.is_finite():
		_make_area(service_pos, service_radius, _mat_service, "ServiceStation", "POSTO")

	set_active_checkpoint(0 if _checkpoint_centers.size() > 0 else -1)


## Define o checkpoint ativo (-1 desliga). Reativar um índice limpa o
## "concluído" dele e dos seguintes (reinício de corrida).
func set_active_checkpoint(index: int) -> void:
	if index < -1 or index >= _checkpoint_centers.size():
		index = -1
	active_checkpoint = index
	_checkpoint_inside = false
	for i: int in _checkpoint_done.size():
		if index >= 0 and i >= index:
			_checkpoint_done[i] = false
	_refresh_checkpoint_markers()


## Registra um carro de tráfego numa rota. `points`: Array de Vector3
## (globais, mínimo 2). `speed`: cruzeiro em m/s. `loop_route`: true volta
## ao início ao fechar o circuito; false vai e volta (ping-pong).
## O agente é reparentado para um PathFollow3D interno (a referência do
## main continua válida). Agentes formam um pool simples: reutilize os
## mesmos nós em vez de criar/destruir carros.
func register_traffic_agent(agent: Node3D, points: Array, speed: float, loop_route: bool) -> void:
	if agent == null or points.size() < 2:
		return
	_ensure_traffic_root()

	var curve := Curve3D.new()
	curve.bake_interval = 2.0
	var local_points: Array[Vector3] = []
	for item: Variant in points:
		var pos: Variant = _as_vector3(item)
		if pos != null:
			local_points.append(_to_local(pos))
	if local_points.size() < 2:
		return
	if loop_route and local_points.size() >= 3:
		# Cantos arredondados: handle de entrada/saida na direcao dos
		# vizinhos, senao o PathFollow gira 90 graus de uma vez na esquina.
		var count := local_points.size()
		for i in count:
			var prev: Vector3 = local_points[(i - 1 + count) % count]
			var next: Vector3 = local_points[(i + 1) % count]
			var here: Vector3 = local_points[i]
			# Teto no handle: sem ele, esquina de circuito longo cortava
			# dezenas de metros por dentro do quarteirao/predio.
			var handle_len := minf(minf(here.distance_to(prev), here.distance_to(next)) * 0.28, 7.0)
			curve.add_point(here, (prev - here).normalized() * handle_len,
				(next - here).normalized() * handle_len)
		var close_len := minf(minf(local_points[0].distance_to(local_points[count - 1]),
			local_points[0].distance_to(local_points[1])) * 0.28, 7.0)
		curve.add_point(local_points[0],
			(local_points[count - 1] - local_points[0]).normalized() * close_len,
			(local_points[1] - local_points[0]).normalized() * close_len)
	else:
		for p in local_points:
			curve.add_point(p)
		if loop_route:
			curve.add_point(curve.get_point_position(0))

	var path := Path3D.new()
	path.name = "TrafficPath%d" % _traffic.size()
	path.curve = curve
	_traffic_root.add_child(path)

	var follow := PathFollow3D.new()
	follow.loop = loop_route
	follow.rotation_mode = PathFollow3D.ROTATION_Y # carros no plano da rua
	path.add_child(follow)

	# Começa no ponto da rota mais próximo de onde o agente já está.
	var length: float = curve.get_baked_length()
	if agent.is_inside_tree() and is_inside_tree():
		follow.progress = clampf(curve.get_closest_offset(_to_local(_global_pos(agent))), 0.0, length)

	if agent.get_parent() != null:
		agent.reparent(follow, false)
	else:
		follow.add_child(agent)
	agent.position = Vector3.ZERO
	agent.rotation = Vector3.ZERO

	# RayCast frontal para frear atrás de carros/jogador/obstáculos.
	var ray := RayCast3D.new()
	ray.name = "TrafficRay"
	ray.position = Vector3(0.0, 0.6, 0.0)
	ray.target_position = Vector3(0.0, 0.0, -9.0) # frente = -Z
	ray.collision_mask = traffic_ray_mask
	ray.collide_with_bodies = true
	ray.collide_with_areas = false
	agent.add_child(ray)
	_exclude_from_ray(ray, agent)

	_traffic.append({
		"agent": agent,
		"path": path,
		"follow": follow,
		"ray": ray,
		"cruise": clampf(speed, 2.0, 30.0),
		"speed": 0.0,
		"direction": 1.0,
		"loop": loop_route,
		"length": length,
		"active": true,
	})


## Nós dos agentes de tráfego registrados (para minimapa etc.).
func remove_traffic_agent(agent: Node3D) -> void:
	for i in range(_traffic.size() - 1, -1, -1):
		if _traffic[i]["agent"] == agent:
			var follow: Node = _traffic[i]["follow"]
			if follow != null and is_instance_valid(follow):
				follow.queue_free()
			_traffic.remove_at(i)

func get_traffic_nodes() -> Array:
	var nodes: Array = []
	nodes.resize(_traffic.size())
	for i: int in _traffic.size():
		nodes[i] = _traffic[i]["agent"]
	return nodes


## Passo principal. O main pode chamar todo frame físico; se chamar,
## o _physics_process interno se cala para não duplicar.
func update_systems(delta: float) -> void:
	_since_external_update = 0.0
	_update(delta)


## Enche o tanque e zera o dano (posto ou cheat do main).
func repair_and_refuel() -> void:
	fuel = max_fuel
	damage = 0.0


## Aplica dano (0..100). Retorna o dano total atual.
func add_damage(amount: float) -> float:
	damage = clampf(damage + amount, 0.0, 100.0)
	return damage


## Velocidade atual do jogador em km/h (leitura do physics/player).
func get_player_kmh() -> float:
	return _read_kmh()


# ------------------------------------------------------------------- update
func _update(delta: float) -> void:
	if delta <= 0.0:
		return
	_pulse_time += delta
	_stream_timer += delta
	if _stream_timer >= stream_interval:
		_stream_timer = 0.0
		_update_streaming()
	_update_events(delta)
	_update_traffic(delta)
	_update_fuel(delta)
	_pulse_active_checkpoint()


func _update_streaming() -> void:
	if _player == null or _chunks.is_empty():
		return
	for entry: Dictionary in _chunks:
		_apply_chunk_state(entry, false)


func _apply_chunk_state(entry: Dictionary, force: bool) -> void:
	var chunk: Node3D = entry["node"]
	if chunk == null or not is_instance_valid(chunk):
		return
	var center: Vector3 = entry["center"]
	var radius: float = entry["radius"]
	var was_active: bool = entry["active"]
	# Distância da borda do chunk ao jogador (não do centro).
	var edge_dist: float = _global_pos(_player).distance_to(center) - radius
	var should_be_active: bool
	if was_active and not force:
		should_be_active = edge_dist <= view_distance + stream_hysteresis
	else:
		should_be_active = edge_dist <= view_distance
	if should_be_active == was_active and not force:
		return
	entry["active"] = should_be_active
	chunk.visible = should_be_active
	chunk.process_mode = Node.PROCESS_MODE_INHERIT if should_be_active else Node.PROCESS_MODE_DISABLED


func _update_events(delta: float) -> void:
	if _player == null:
		return
	var pos: Vector3 = _global_pos(_player)
	_update_checkpoint(pos)
	_update_drift(delta, pos)
	_update_radar(delta, pos)
	_update_service(pos)


func _update_checkpoint(pos: Vector3) -> void:
	if active_checkpoint < 0 or active_checkpoint >= _checkpoint_centers.size():
		_checkpoint_inside = false
		return
	var inside: bool = _horizontal_distance(pos, _checkpoint_centers[active_checkpoint]) <= checkpoint_radius
	if inside and not _checkpoint_inside:
		var reached: int = active_checkpoint
		_checkpoint_done[reached] = true
		# Avança antes de emitir: o main pode sobrescrever no handler.
		active_checkpoint = reached + 1 if reached + 1 < _checkpoint_centers.size() else -1
		_checkpoint_inside = false
		_refresh_checkpoint_markers()
		checkpoint_reached.emit(reached)
	else:
		_checkpoint_inside = inside


func _update_drift(delta: float, pos: Vector3) -> void:
	if not _drift_center.is_finite():
		return
	var inside: bool = _horizontal_distance(pos, _drift_center) <= drift_zone_radius
	if not inside:
		if _drift_inside:
			_flush_drift_points() # entrega o resto ao sair da zona
		_drift_inside = false
		return
	_drift_inside = true

	var velocity: Vector3 = _read_velocity()
	velocity.y = 0.0
	var speed_ms: float = velocity.length()
	var kmh: float = speed_ms * 3.6
	if kmh < drift_min_kmh or speed_ms < 0.5:
		return
	var forward: Vector3 = -_global_basis(_player).z
	forward.y = 0.0
	if forward.length_squared() < 0.001:
		return
	forward = forward.normalized()
	# Ângulo entre para onde o carro aponta e para onde ele realmente vai.
	var cos_angle: float = clampf(forward.dot(velocity / speed_ms), -1.0, 1.0)
	var angle_deg: float = rad_to_deg(acos(cos_angle))
	if angle_deg < 14.0 or angle_deg > 75.0:
		return # reto demais não é drift; girando demais é rodopio
	var rate: float = (angle_deg - 12.0) * kmh * 0.02 * drift_points_multiplier
	_drift_pending_points += rate * delta
	total_drift_points += rate * delta
	_drift_emit_timer += delta
	if _drift_emit_timer >= 0.25:
		_drift_emit_timer = 0.0
		_flush_drift_points()


func _flush_drift_points() -> void:
	if _drift_pending_points >= 1.0:
		drift_zone_points.emit(_drift_pending_points)
		_drift_pending_points = 0.0


func _update_radar(delta: float, pos: Vector3) -> void:
	_radar_cooldown_left = maxf(_radar_cooldown_left - delta, 0.0)
	if not _radar_pos.is_finite():
		return
	var inside: bool = _horizontal_distance(pos, _radar_pos) <= radar_radius
	if inside and not _radar_inside and _radar_cooldown_left <= 0.0:
		var kmh: float = _read_kmh()
		if kmh > radar_speed_limit_kmh:
			_radar_cooldown_left = radar_cooldown
			var reward: int = mini(50 + int((kmh - radar_speed_limit_kmh) * 2.0), 500)
			radar_triggered.emit(kmh, reward)
	_radar_inside = inside


func _update_service(pos: Vector3) -> void:
	if not _service_pos.is_finite():
		return
	var inside: bool = _horizontal_distance(pos, _service_pos) <= service_radius
	if inside and not _service_inside:
		# So avisa que chegou ao posto. Reparar/abastecer e acao paga do
		# jogador no botao de interacao; passar perto nao conserta de graca.
		if fuel < max_fuel - 0.5 or damage > 0.5:
			service_station_used.emit()
	_service_inside = inside


func _update_fuel(delta: float) -> void:
	if _player == null or fuel <= 0.0:
		return
	var kmh: float = _read_kmh()
	if kmh > 3.0:
		fuel = maxf(fuel - fuel_consumption * (0.4 + kmh / 90.0) * delta, 0.0)


func _update_traffic(delta: float) -> void:
	if _traffic.is_empty():
		return
	var player_pos: Vector3 = _global_pos(_player) if _player != null else Vector3.ZERO
	var active_r2: float = traffic_active_radius * traffic_active_radius
	var hide_r2: float = (traffic_active_radius + 60.0) * (traffic_active_radius + 60.0)

	for entry: Dictionary in _traffic:
		var agent: Node3D = entry["agent"]
		var follow: PathFollow3D = entry["follow"]
		if agent == null or not is_instance_valid(agent) or follow == null:
			continue

		# Streaming simples do tráfego: longe congela e some (com histerese).
		if _player != null:
			var dist2: float = _global_pos(agent).distance_squared_to(player_pos)
			var was_active: bool = entry["active"]
			var now_active: bool = dist2 <= (hide_r2 if was_active else active_r2)
			if now_active != was_active:
				entry["active"] = now_active
				agent.visible = now_active
			if not now_active:
				continue

		var cruise: float = entry["cruise"]
		var target_speed: float = cruise

		# Freia pelo RayCast frontal (carro, jogador ou obstáculo).
		var ray: RayCast3D = entry["ray"]
		if ray != null and ray.enabled:
			ray.force_raycast_update()
			if ray.is_colliding():
				# So freia pelo jogador (camada 2). Parede/guard-rail da
				# propria rota (camada 1) nao pode travar o agente p/ sempre
				# no meio da curva de retorno.
				var collider := ray.get_collider() as CollisionObject3D
				if collider != null and (collider.collision_layer & 2) != 0:
					var hit_dist: float = _global_pos(ray).distance_to(ray.get_collision_point())
					if hit_dist < 4.5:
						target_speed = 0.0
					elif hit_dist < 9.0:
						target_speed = minf(target_speed, cruise * 0.35)

		# Rede de segurança: jogador bem à frente mesmo sem corpo no ray.
		if _player != null:
			var to_player: Vector3 = player_pos - _global_pos(agent)
			to_player.y = 0.0
			var dist: float = to_player.length()
			if dist > 0.01 and dist < 10.0:
				var fwd: Vector3 = -_global_basis(agent).z
				fwd.y = 0.0
				if fwd.length_squared() > 0.001 and fwd.normalized().dot(to_player / dist) > 0.72:
					target_speed = 0.0 if dist < 5.0 else minf(target_speed, cruise * 0.3)

		# Nao atravessa outro agente: se ha carro logo a frente na mesma
		# faixa, acompanha a velocidade dele (ou para, se colado).
		var my_pos: Vector3 = _global_pos(agent)
		var my_fwd: Vector3 = -_global_basis(agent).z
		my_fwd.y = 0.0
		if my_fwd.length_squared() > 0.001:
			my_fwd = my_fwd.normalized()
			for other in _traffic:
				if other == entry:
					continue
				var other_agent: Node3D = other["agent"]
				if other_agent == null or not is_instance_valid(other_agent) or not other_agent.visible:
					continue
				var to_other: Vector3 = _global_pos(other_agent) - my_pos
				to_other.y = 0.0
				var ahead: float = to_other.dot(my_fwd)
				if ahead > 0.5 and ahead < 8.0:
					var lateral: float = absf(to_other.dot(Vector3(-my_fwd.z, 0.0, my_fwd.x)))
					if lateral < 1.7:
						if ahead < 4.6:
							target_speed = 0.0
						else:
							target_speed = minf(target_speed, float(other["speed"]) * 0.92 + 0.4)

		var speed: float = entry["speed"]
		var step: float = (traffic_brake if target_speed < speed else traffic_accel) * delta
		speed = move_toward(speed, target_speed, step)
		entry["speed"] = speed

		var direction: float = entry["direction"]
		var length: float = entry["length"]
		var progress: float = follow.progress + speed * direction * delta
		if bool(entry["loop"]):
			progress = fposmod(progress, maxf(length, 0.01))
		else:
			if progress >= length:
				progress = length
				direction = -1.0
			elif progress <= 0.0:
				progress = 0.0
				direction = 1.0
			entry["direction"] = direction
			# Na volta, vira o carro suavemente para o sentido do movimento.
			var target_yaw: float = 0.0 if direction > 0.0 else PI
			agent.rotation.y = lerp_angle(agent.rotation.y, target_yaw, clampf(delta * 3.5, 0.0, 1.0))
		follow.progress = progress


func _pulse_active_checkpoint() -> void:
	if active_checkpoint < 0 or active_checkpoint >= _checkpoint_markers.size():
		return
	var marker: MeshInstance3D = _checkpoint_markers[active_checkpoint]
	if marker != null and is_instance_valid(marker):
		var s: float = 1.0 + sin(_pulse_time * 3.2) * 0.07
		marker.scale = Vector3(s, 1.0, s)


# --------------------------------------------------------- leitura do jogador
func _read_velocity() -> Vector3:
	var source: Node = _physics if _physics != null else _player
	if source == null:
		return Vector3.ZERO
	if source.has_method("get_velocity"):
		var v: Variant = source.call("get_velocity")
		if v is Vector3:
			return v
	if source is CharacterBody3D:
		return (source as CharacterBody3D).velocity
	if source is RigidBody3D:
		return (source as RigidBody3D).linear_velocity
	for prop_name: String in ["velocity", "linear_velocity", "vel"]:
		if _physics_props.has(prop_name):
			var v: Variant = source.get(prop_name)
			if v is Vector3:
				return v
	# Último recurso: velocidade do player, se for corpo físico.
	if _player is CharacterBody3D:
		return (_player as CharacterBody3D).velocity
	if _player is RigidBody3D:
		return (_player as RigidBody3D).linear_velocity
	return Vector3.ZERO


func _read_kmh() -> float:
	var source: Node = _physics if _physics != null else _player
	if source != null:
		if source.has_method("get_speed_kmh"):
			var v: Variant = source.call("get_speed_kmh")
			if v is float or v is int:
				return absf(float(v))
		for prop_name: String in ["speed_kmh", "kmh"]:
			if _physics_props.has(prop_name):
				var v: Variant = source.get(prop_name)
				if v is float or v is int:
					return absf(float(v))
	var velocity: Vector3 = _read_velocity()
	velocity.y = 0.0
	return velocity.length() * 3.6


# ------------------------------------------------------------------ criação
func _ensure_traffic_root() -> void:
	if _traffic_root == null or not is_instance_valid(_traffic_root):
		_traffic_root = Node3D.new()
		_traffic_root.name = "Traffic"
		add_child(_traffic_root)


func _ensure_materials() -> void:
	if _mat_checkpoint_active != null:
		return
	_mat_checkpoint_active = _make_material(Color(1.0, 0.55, 0.1, 0.9), 1.6)
	_mat_checkpoint_idle = _make_material(Color(0.35, 0.7, 1.0, 0.35), 0.7)
	_mat_drift = _make_material(Color(0.15, 0.85, 1.0, 0.22), 1.1)
	_mat_radar = _make_material(Color(1.0, 0.25, 0.3, 0.25), 1.1)
	_mat_service = _make_material(Color(0.25, 1.0, 0.55, 0.25), 1.1)


func _make_material(color: Color, emission_energy: float) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	mat.albedo_color = color
	mat.emission_enabled = true
	mat.emission = Color(color.r, color.g, color.b)
	mat.emission_energy_multiplier = emission_energy
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.no_depth_test = false
	return mat


## Area3D cilíndrica + disco visual no chão + rótulo 3D.
## A detecção do jogador é por distância no update (funciona mesmo se o
## player for só visual, sem corpo físico); a Area3D existe para o main
## poder conectar body_entered se quiser, e marca o volume no editor.
func _make_area(center: Vector3, radius: float, mat: Material, area_name: String, label_text: String) -> Area3D:
	var area := Area3D.new()
	area.name = area_name
	area.position = _to_local(center)
	area.monitoring = true
	area.monitorable = false
	var shape := CollisionShape3D.new()
	var cylinder := CylinderShape3D.new()
	cylinder.radius = radius
	cylinder.height = 8.0
	shape.shape = cylinder
	shape.position.y = 4.0
	area.add_child(shape)

	var disc := MeshInstance3D.new()
	var disc_mesh := CylinderMesh.new()
	disc_mesh.top_radius = radius
	disc_mesh.bottom_radius = radius
	disc_mesh.height = 0.12
	disc_mesh.radial_segments = 40
	disc.mesh = disc_mesh
	disc.material_override = mat
	disc.position.y = 0.08
	area.add_child(disc)

	area.add_child(_make_label(label_text, mat))
	_events_root.add_child(area)
	return area


func _make_checkpoint_marker(center: Vector3, number: int) -> MeshInstance3D:
	var area := Area3D.new()
	area.name = "Checkpoint%d" % number
	area.position = _to_local(center)
	area.monitoring = true
	area.monitorable = false
	var shape := CollisionShape3D.new()
	var cylinder := CylinderShape3D.new()
	cylinder.radius = checkpoint_radius
	cylinder.height = 8.0
	shape.shape = cylinder
	shape.position.y = 4.0
	area.add_child(shape)

	# Anel vertical neon estilo portão de corrida.
	var marker := MeshInstance3D.new()
	var torus := TorusMesh.new()
	torus.inner_radius = checkpoint_radius * 0.82
	torus.outer_radius = checkpoint_radius
	torus.rings = 36
	torus.ring_segments = 10
	marker.mesh = torus
	marker.material_override = _mat_checkpoint_idle
	marker.position.y = checkpoint_radius * 0.85
	area.add_child(marker)

	area.add_child(_make_label(str(number), _mat_checkpoint_active))
	_events_root.add_child(area)
	return marker


func _make_label(text: String, mat: Material) -> Label3D:
	var label := Label3D.new()
	label.text = text
	label.font_size = 96
	label.pixel_size = 0.02
	label.modulate = Color(1, 1, 1, 0.95)
	label.outline_size = 12
	label.outline_modulate = Color(0.02, 0.05, 0.12, 0.9)
	label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	label.no_depth_test = false # nao atravessa predio: le ao se aproximar
	label.position.y = 7.5
	if mat is StandardMaterial3D:
		label.modulate = (mat as StandardMaterial3D).albedo_color.lightened(0.35)
	return label


func _refresh_checkpoint_markers() -> void:
	for i: int in _checkpoint_markers.size():
		var marker: MeshInstance3D = _checkpoint_markers[i]
		if marker == null or not is_instance_valid(marker):
			continue
		marker.visible = not _checkpoint_done[i]
		marker.material_override = _mat_checkpoint_active if i == active_checkpoint else _mat_checkpoint_idle
		if i != active_checkpoint:
			marker.scale = Vector3.ONE


func _exclude_from_ray(ray: RayCast3D, root: Node) -> void:
	if root is CollisionObject3D:
		ray.add_exception(root as CollisionObject3D)
	for child: Node in root.get_children():
		_exclude_from_ray(ray, child)


# ------------------------------------------------------------------ utilidades
func _as_vector3(item: Variant) -> Variant:
	if item is Vector3:
		return item
	if item is Node3D:
		return _global_pos(item as Node3D)
	if item is Vector2:
		var v: Vector2 = item
		return Vector3(v.x, 0.0, v.y)
	return null


func _to_local(global_pos: Vector3) -> Vector3:
	# API recebe posições globais; filhos precisam de posição local.
	# Sem estar na árvore (ou na origem), global == local.
	if is_inside_tree():
		return to_local(global_pos)
	return global_pos


func _horizontal_distance(a: Vector3, b: Vector3) -> float:
	var dx: float = a.x - b.x
	var dz: float = a.z - b.z
	return sqrt(dx * dx + dz * dz)


## Posição global sem erro se o nó ainda não entrou na árvore
## (main montando a cena no _ready/_init).
func _global_pos(node: Node3D) -> Vector3:
	if node == null:
		return Vector3.ZERO
	return node.global_position if node.is_inside_tree() else node.position


func _global_basis(node: Node3D) -> Basis:
	if node == null:
		return Basis.IDENTITY
	return node.global_transform.basis if node.is_inside_tree() else node.transform.basis
