extends Node3D

# Luminary Maze: Twilight Gardens — procedural maze adventure.
const MAZE_SIZE := 21
const CELL_SIZE := 3.4
const WALL_HEIGHT := 4.6
const GEM_TARGET := 18
const PLAYER_SPEED := 7.8
const PLAYER_ACCEL := 24.0
const GUARDIAN_SPEED := 4.6

var maze: Array = []
var rng := RandomNumberGenerator.new()
var player: CharacterBody3D
var guardian: CharacterBody3D
var camera: Camera3D
var hud: Label
var hint: Label
var gems: Array[Node3D] = []
var collected := 0
var score := 0
var elapsed_seconds := 0.0
var stage := 1
var camera_yaw := 0.0
var touch_origin := Vector2.ZERO
var touch_vector := Vector2.ZERO
var touch_active := false
var guardian_repath := 0.0
var guardian_path: Array[Vector2i] = []
var game_won := false
var game_started := false
var start_overlay: Control
var message_timer := 0.0
var gate: Node3D

func _ready() -> void:
	var progress := ConfigFile.new()
	if progress.load("user://luminary_progress.cfg") == OK:
		stage = int(progress.get_value("progress", "stage", 1))
	rng.randomize()
	_generate_maze()
	_build_environment()
	_build_world()
	_build_gems()
	_build_gate()
	_build_player()
	_build_guardian()
	_build_hud()
	_show_message("LUMINARY MAZE  •  FIND THE 18 CRYSTALS")

func _generate_maze() -> void:
	maze.clear()
	for z in range(MAZE_SIZE):
		var row: Array = []
		for x in range(MAZE_SIZE):
			row.append(true)
		maze.append(row)

	var stack: Array[Vector2i] = [Vector2i(1, 1)]
	maze[1][1] = false
	while not stack.is_empty():
		var current: Vector2i = stack[stack.size() - 1]
		var choices: Array[Vector2i] = []
		for direction in [Vector2i(0, -2), Vector2i(2, 0), Vector2i(0, 2), Vector2i(-2, 0)]:
			var next_cell: Vector2i = current + direction
			if next_cell.x > 0 and next_cell.x < MAZE_SIZE - 1 and next_cell.y > 0 and next_cell.y < MAZE_SIZE - 1:
				if maze[next_cell.y][next_cell.x]:
					choices.append(direction)
		if choices.is_empty():
			stack.pop_back()
		else:
			var direction: Vector2i = choices[rng.randi_range(0, choices.size() - 1)]
			var next_cell: Vector2i = current + direction
			maze[current.y + direction.y / 2][current.x + direction.x / 2] = false
			maze[next_cell.y][next_cell.x] = false
			stack.append(next_cell)

func _build_environment() -> void:
	var world := WorldEnvironment.new()
	var environment := Environment.new()
	environment.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_material := ProceduralSkyMaterial.new()
	sky_material.sky_top_color = Color(0.025, 0.045, 0.12)
	sky_material.sky_horizon_color = Color(0.30, 0.16, 0.28)
	sky_material.ground_bottom_color = Color(0.025, 0.035, 0.045)
	sky_material.ground_horizon_color = Color(0.12, 0.12, 0.17)
	sky.sky_material = sky_material
	environment.sky = sky
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color(0.48, 0.55, 0.72)
	environment.ambient_light_energy = 0.72
	environment.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	world.environment = environment
	add_child(world)

	var moonlight := DirectionalLight3D.new()
	moonlight.rotation_degrees = Vector3(-52, -28, 0)
	moonlight.light_color = Color(0.62, 0.72, 1.0)
	moonlight.light_energy = 0.48
	add_child(moonlight)

func _build_world() -> void:
	var extent := MAZE_SIZE * CELL_SIZE
	var ground := _make_box(Vector3(extent + 8.0, 0.8, extent + 8.0), Color(0.075, 0.14, 0.095))
	ground.position.y = -0.48
	add_child(ground)

	var hedge_material := _material(Color(0.075, 0.25, 0.15), 0.0, 0.08)
	var leaf_top_material := _material(Color(0.12, 0.34, 0.19), 0.0, 0.12)
	for z in range(MAZE_SIZE):
		for x in range(MAZE_SIZE):
			if maze[z][x]:
				var center := _cell_world(Vector2i(x, z))
				var wall := _make_box(Vector3(CELL_SIZE * 0.96, WALL_HEIGHT, CELL_SIZE * 0.96), hedge_material)
				wall.position = center + Vector3(0, WALL_HEIGHT * 0.5, 0)
				add_child(wall)
				var crown := MeshInstance3D.new()
				var crown_mesh := BoxMesh.new()
				crown_mesh.size = Vector3(CELL_SIZE * 0.99, 0.38, CELL_SIZE * 0.99)
				crown.mesh = crown_mesh
				crown.material_override = leaf_top_material
				crown.position = center + Vector3(0, WALL_HEIGHT + 0.12, 0)
				add_child(crown)

	_add_garden_lanterns()
	_add_border_trees()

func _add_garden_lanterns() -> void:
	var placed := 0
	for z in range(1, MAZE_SIZE - 1, 4):
		for x in range(1, MAZE_SIZE - 1, 4):
			if not maze[z][x] and placed < 12:
				var p := _cell_world(Vector2i(x, z))
				var post := _make_box(Vector3(0.16, 1.9, 0.16), Color(0.16, 0.13, 0.11))
				post.position = p + Vector3(0, 0.95, 0)
				add_child(post)
				var glow := MeshInstance3D.new()
				var orb := SphereMesh.new()
				orb.radius = 0.22
				orb.height = 0.44
				glow.mesh = orb
				glow.material_override = _material(Color(1.0, 0.66, 0.28), 0.0, 2.4)
				glow.position = p + Vector3(0, 2.05, 0)
				add_child(glow)
				var light := OmniLight3D.new()
				light.position = p + Vector3(0, 2.05, 0)
				light.light_color = Color(1.0, 0.58, 0.24)
				light.light_energy = 1.15
				light.omni_range = 6.5
				add_child(light)
				placed += 1

func _add_border_trees() -> void:
	for i in range(0, MAZE_SIZE, 2):
		for side in [-1, MAZE_SIZE]:
			for axis in [0, 1]:
				var x := i if axis == 0 else side
				var z := side if axis == 0 else i
				var p := _cell_world(Vector2i(x, z))
				var trunk := _make_box(Vector3(0.55, 2.8, 0.55), Color(0.16, 0.105, 0.075))
				trunk.position = p + Vector3(0, 1.4, 0)
				add_child(trunk)
				var crown := MeshInstance3D.new()
				var crown_mesh := SphereMesh.new()
				crown_mesh.radius = 1.45
				crown_mesh.height = 2.7
				crown.mesh = crown_mesh
				crown.material_override = _material(Color(0.055, 0.19, 0.12))
				crown.position = p + Vector3(0, 3.0, 0)
				add_child(crown)

func _build_gems() -> void:
	var candidates: Array[Vector2i] = []
	for z in range(1, MAZE_SIZE - 1):
		for x in range(1, MAZE_SIZE - 1):
			if not maze[z][x] and Vector2i(x, z) != Vector2i(1, 1) and Vector2i(x, z) != Vector2i(MAZE_SIZE - 2, MAZE_SIZE - 2):
				candidates.append(Vector2i(x, z))
	for i in range(min(GEM_TARGET, candidates.size())):
		var index := rng.randi_range(0, candidates.size() - 1)
		var cell: Vector2i = candidates[index]
		candidates.remove_at(index)
		var gem := Node3D.new()
		gem.position = _cell_world(cell) + Vector3(0, 0.95, 0)
		var crystal := MeshInstance3D.new()
		var mesh := PrismMesh.new()
		mesh.size = Vector3(0.72, 1.0, 0.72)
		crystal.mesh = mesh
		crystal.rotation_degrees = Vector3(0, 0, 45)
		crystal.material_override = _material(Color(0.12, 0.85, 1.0), 0.35, 2.2)
		gem.add_child(crystal)
		var glow := OmniLight3D.new()
		glow.light_color = Color(0.12, 0.72, 1.0)
		glow.light_energy = 0.7
		glow.omni_range = 3.4
		gem.add_child(glow)
		add_child(gem)
		gems.append(gem)

func _build_gate() -> void:
	gate = Node3D.new()
	gate.position = _cell_world(Vector2i(MAZE_SIZE - 2, MAZE_SIZE - 2))
	var frame_material := _material(Color(0.22, 0.48, 0.58), 0.45, 0.65)
	for side in [-1.0, 1.0]:
		var pillar := MeshInstance3D.new()
		var pillar_mesh := BoxMesh.new()
		pillar_mesh.size = Vector3(0.42, 4.2, 0.5)
		pillar.mesh = pillar_mesh
		pillar.material_override = frame_material
		pillar.position = Vector3(side * 1.35, 2.1, 0)
		gate.add_child(pillar)
	var arch := MeshInstance3D.new()
	var arch_mesh := BoxMesh.new()
	arch_mesh.size = Vector3(3.1, 0.42, 0.5)
	arch.mesh = arch_mesh
	arch.material_override = frame_material
	arch.position = Vector3(0, 4.1, 0)
	gate.add_child(arch)
	var portal := MeshInstance3D.new()
	var portal_mesh := PlaneMesh.new()
	portal_mesh.size = Vector2(2.2, 3.4)
	portal.mesh = portal_mesh
	portal.material_override = _material(Color(0.12, 0.72, 1.0), 0.0, 1.8)
	portal.position = Vector3(0, 1.9, -0.12)
	gate.add_child(portal)
	add_child(gate)

func _build_player() -> void:
	player = CharacterBody3D.new()
	player.name = "Hero"
	player.position = _cell_world(Vector2i(1, 1)) + Vector3(0, 1.05, 0)
	var collision := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.43
	capsule.height = 1.85
	collision.shape = capsule
	player.add_child(collision)
	var body := MeshInstance3D.new()
	var body_mesh := CapsuleMesh.new()
	body_mesh.radius = 0.43
	body_mesh.height = 1.85
	body.mesh = body_mesh
	body.material_override = _material(Color(0.16, 0.72, 0.82), 0.12, 0.12)
	player.add_child(body)
	var shoulder := MeshInstance3D.new()
	var mantle := BoxMesh.new()
	mantle.size = Vector3(0.95, 0.35, 0.42)
	shoulder.mesh = mantle
	shoulder.material_override = _material(Color(0.12, 0.23, 0.38))
	shoulder.position = Vector3(0, 0.38, 0)
	player.add_child(shoulder)
	add_child(player)

	camera = Camera3D.new()
	camera.current = true
	camera.fov = 70
	add_child(camera)
	_update_camera(0.0)

func _build_guardian() -> void:
	guardian = CharacterBody3D.new()
	guardian.name = "HornedGuardian"
	guardian.position = _cell_world(Vector2i(MAZE_SIZE - 2, 1)) + Vector3(0, 1.0, 0)
	var collision := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.62
	capsule.height = 2.15
	collision.shape = capsule
	guardian.add_child(collision)
	var body := MeshInstance3D.new()
	var body_mesh := CapsuleMesh.new()
	body_mesh.radius = 0.62
	body_mesh.height = 2.15
	body.mesh = body_mesh
	body.material_override = _material(Color(0.20, 0.12, 0.25), 0.0, 0.22)
	guardian.add_child(body)
	for side in [-1.0, 1.0]:
		var horn := MeshInstance3D.new()
		var horn_mesh := CylinderMesh.new()
		horn_mesh.top_radius = 0.025
		horn_mesh.bottom_radius = 0.19
		horn_mesh.height = 0.85
		horn.mesh = horn_mesh
		horn.material_override = _material(Color(0.78, 0.62, 0.38), 0.18, 0.1)
		horn.position = Vector3(side * 0.42, 0.93, -0.08)
		horn.rotation_degrees = Vector3(0, 0, side * -24.0)
		guardian.add_child(horn)
	var eyes := MeshInstance3D.new()
	var eyes_mesh := BoxMesh.new()
	eyes_mesh.size = Vector3(0.5, 0.12, 0.12)
	eyes.mesh = eyes_mesh
	eyes.material_override = _material(Color(1.0, 0.12, 0.08), 0.0, 2.0)
	eyes.position = Vector3(0, 0.48, -0.52)
	guardian.add_child(eyes)
	add_child(guardian)

func _build_hud() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	hud = Label.new()
	hud.position = Vector2(28, 22)
	hud.add_theme_font_size_override("font_size", 25)
	hud.add_theme_color_override("font_color", Color(0.88, 0.96, 1.0))
	layer.add_child(hud)
	hint = Label.new()
	hint.anchor_left = 0.0
	hint.anchor_top = 1.0
	hint.anchor_right = 1.0
	hint.anchor_bottom = 1.0
	hint.offset_left = 24
	hint.offset_top = -58
	hint.offset_right = -24
	hint.offset_bottom = -12
	hint.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	hint.add_theme_font_size_override("font_size", 17)
	hint.add_theme_color_override("font_color", Color(0.94, 0.84, 0.65))
	layer.add_child(hint)
	_update_hud()
	start_overlay = Control.new()
	start_overlay.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	layer.add_child(start_overlay)
	var shade := ColorRect.new()
	shade.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	shade.color = Color(0.015, 0.035, 0.075, 0.88)
	start_overlay.add_child(shade)
	var center := CenterContainer.new()
	center.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	start_overlay.add_child(center)
	var menu := VBoxContainer.new()
	menu.add_theme_constant_override("separation", 22)
	menu.alignment = BoxContainer.ALIGNMENT_CENTER
	center.add_child(menu)
	var title := Label.new()
	title.text = "LUMINARY MAZE"
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	title.add_theme_font_size_override("font_size", 46)
	title.add_theme_color_override("font_color", Color(0.55, 0.91, 1.0))
	menu.add_child(title)
	var subtitle := Label.new()
	subtitle.text = "COLLECT 18 CRYSTALS  •  ESCAPE THE GUARDIAN"
	subtitle.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	subtitle.add_theme_font_size_override("font_size", 18)
	subtitle.add_theme_color_override("font_color", Color(0.88, 0.91, 0.98))
	menu.add_child(subtitle)
	var start_button := Button.new()
	start_button.text = "ENTER THE MAZE"
	start_button.custom_minimum_size = Vector2(280, 64)
	start_button.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	start_button.add_theme_font_size_override("font_size", 24)
	start_button.pressed.connect(_start_game)
	menu.add_child(start_button)

func _start_game() -> void:
	game_started = true
	if start_overlay:
		start_overlay.hide()
	_show_message("COLLECT THE 18 CRYSTALS  •  FIND THE EXIT")

func _update_hud() -> void:
	if hud:
		hud.text = "LUMINARY MAZE   STAGE %02d   SCORE %06d   TIME %03d   CRYSTALS %02d / %02d" % [stage, score, int(elapsed_seconds), collected, GEM_TARGET]
	if hint:
		hint.text = "DRAG LEFT SIDE TO MOVE  •  DRAG RIGHT SIDE TO LOOK  •  ESCAPE THE GUARDIAN"

func _make_box(size: Vector3, color: Color) -> StaticBody3D:
	var body := StaticBody3D.new()
	var mesh_instance := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh_instance.mesh = mesh
	mesh_instance.material_override = _material(color)
	body.add_child(mesh_instance)
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = size
	collision.shape = shape
	body.add_child(collision)
	return body

func _material(color: Color, metallic: float = 0.0, emission: float = 0.0) -> StandardMaterial3D:
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	material.metallic = metallic
	material.roughness = 0.62
	if emission > 0.0:
		material.emission_enabled = true
		material.emission = color
		material.emission_energy_multiplier = emission
	return material

func _cell_world(cell: Vector2i) -> Vector3:
	var center := float(MAZE_SIZE - 1) * 0.5
	return Vector3((float(cell.x) - center) * CELL_SIZE, 0, (float(cell.y) - center) * CELL_SIZE)

func _world_to_cell(position: Vector3) -> Vector2i:
	var center := float(MAZE_SIZE - 1) * 0.5
	return Vector2i(
		clampi(roundi(position.x / CELL_SIZE + center), 0, MAZE_SIZE - 1),
		clampi(roundi(position.z / CELL_SIZE + center), 0, MAZE_SIZE - 1)
	)

func _show_message(value: String) -> void:
	if hud:
		hud.text = value
	message_timer = 3.0

func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_ENTER and not game_started:
			_start_game()
			return
		if event.keycode == KEY_R:
			get_tree().reload_current_scene()
			return
		if event.keycode == KEY_ENTER and game_won:
			var progress := ConfigFile.new()
			progress.load("user://luminary_progress.cfg")
			stage = int(progress.get_value("progress", "stage", stage)) + 1
			progress.set_value("progress", "stage", stage)
			progress.save("user://luminary_progress.cfg")
			get_tree().reload_current_scene()
			return
	if event is InputEventScreenTouch:
		if event.pressed:
			touch_origin = event.position
			touch_active = true
			touch_vector = Vector2.ZERO
		else:
			touch_active = false
			touch_vector = Vector2.ZERO
	elif event is InputEventScreenDrag and touch_active:
		var drag_delta: Vector2 = event.position - touch_origin
		if touch_origin.x < get_viewport().get_visible_rect().size.x * 0.5:
			touch_vector = Vector2(clampf(drag_delta.x / 85.0, -1.0, 1.0), clampf(drag_delta.y / 85.0, -1.0, 1.0))
		else:
			camera_yaw -= event.relative.x * 0.004
	elif event is InputEventMouseMotion and Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT):
		camera_yaw -= event.relative.x * 0.004

func _process(delta: float) -> void:
	if not game_started:
		return
	if not game_won:
		elapsed_seconds += delta
	for i in range(gems.size() - 1, -1, -1):
		var gem: Node3D = gems[i]
		if is_instance_valid(gem):
			gem.rotation.y += delta * 1.4
			gem.position.y = 0.95 + sin(Time.get_ticks_msec() * 0.002 + float(i)) * 0.13
			if player.global_position.distance_to(gem.global_position) < 1.25:
				gem.queue_free()
				gems.remove_at(i)
				collected += 1
				score += 100
				_update_hud()
				_show_message("CRYSTAL FOUND  •  %02d / %02d" % [collected, GEM_TARGET])
	if not game_won and player.global_position.distance_to(gate.global_position) < 2.0:
		if collected >= GEM_TARGET:
			game_won = true
			_show_message("MAZE CONQUERED  •  NEXT STAGE")
		else:
			_show_message("THE GATE NEEDS %d MORE CRYSTALS" % (GEM_TARGET - collected))
	if not game_won and player.global_position.distance_to(guardian.global_position) < 1.35:
		player.global_position = _cell_world(Vector2i(1, 1)) + Vector3(0, 1.05, 0)
		player.velocity = Vector3.ZERO
		score = maxi(0, score - 50)
		_show_message("THE GUARDIAN FOUND YOU  •  TRY AGAIN")

func _physics_process(delta: float) -> void:
	if not game_started or game_won:
		return
	var input_vector := Vector2.ZERO
	input_vector.x = float(Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT)) - float(Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT))
	input_vector.y = float(Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN)) - float(Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP))
	if touch_vector.length() > 0.12:
		input_vector = touch_vector
	input_vector = input_vector.limit_length()
	var forward := Vector3(sin(camera_yaw), 0, cos(camera_yaw))
	var right := Vector3(forward.z, 0, -forward.x)
	var direction := (right * input_vector.x - forward * input_vector.y).normalized()
	var target_velocity := direction * PLAYER_SPEED
	player.velocity.x = move_toward(player.velocity.x, target_velocity.x, PLAYER_ACCEL * delta)
	player.velocity.z = move_toward(player.velocity.z, target_velocity.z, PLAYER_ACCEL * delta)
	if not player.is_on_floor():
		player.velocity.y -= 22.0 * delta
	else:
		player.velocity.y = -0.2
	player.move_and_slide()
	if direction.length() > 0.1:
		player.rotation.y = lerp_angle(player.rotation.y, atan2(direction.x, direction.z), delta * 9.0)
	_update_camera(delta)
	_update_guardian(delta)

func _update_camera(delta: float) -> void:
	if not camera or not player:
		return
	var behind := Vector3(sin(camera_yaw), 0, cos(camera_yaw)) * 8.2
	var desired := player.global_position + Vector3(0, 5.0, 0) + behind
	if delta <= 0.0:
		camera.global_position = desired
	else:
		camera.global_position = camera.global_position.lerp(desired, min(1.0, delta * 5.5))
	camera.look_at(player.global_position + Vector3(0, 0.9, 0), Vector3.UP)

func _update_guardian(delta: float) -> void:
	guardian_repath -= delta
	if guardian_repath <= 0.0:
		guardian_path = _find_path(_world_to_cell(guardian.global_position), _world_to_cell(player.global_position))
		guardian_repath = 0.55
	if guardian_path.size() > 1:
		var target := _cell_world(guardian_path[1]) + Vector3(0, 1.0, 0)
		var flat := target - guardian.global_position
		flat.y = 0
		if flat.length() < 0.42:
			guardian_path.remove_at(0)
		else:
			var direction := flat.normalized()
			guardian.velocity.x = direction.x * GUARDIAN_SPEED
			guardian.velocity.z = direction.z * GUARDIAN_SPEED
			guardian.velocity.y = -0.2
			guardian.move_and_slide()
			guardian.rotation.y = lerp_angle(guardian.rotation.y, atan2(direction.x, direction.z), delta * 5.0)

func _find_path(start: Vector2i, goal: Vector2i) -> Array[Vector2i]:
	var result: Array[Vector2i] = []
	if start == goal:
		return result
	var queue: Array[Vector2i] = [start]
	var previous: Dictionary = {start: start}
	while not queue.is_empty():
		var current: Vector2i = queue.pop_front()
		if current == goal:
			break
		for direction in [Vector2i(0, -1), Vector2i(1, 0), Vector2i(0, 1), Vector2i(-1, 0)]:
			var next_cell: Vector2i = current + direction
			if next_cell.x >= 0 and next_cell.x < MAZE_SIZE and next_cell.y >= 0 and next_cell.y < MAZE_SIZE:
				if not maze[next_cell.y][next_cell.x] and not previous.has(next_cell):
					previous[next_cell] = current
					queue.append(next_cell)
	if not previous.has(goal):
		return result
	var cursor: Vector2i = goal
	while cursor != start:
		result.push_front(cursor)
		cursor = previous[cursor]
	result.push_front(start)
	return result
