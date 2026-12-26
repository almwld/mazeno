extends Node3D

const CITY_BLOCKS := 7
const BLOCK_SIZE := 34.0
const PLAYER_SPEED := 9.0
const PLAYER_ACCEL := 26.0

var player: CharacterBody3D
var camera: Camera3D
var hud: Label
var touch_origin := Vector2.ZERO
var touch_vector := Vector2.ZERO
var touch_active := false
var camera_yaw := 0.0
var message_timer := 0.0

func _ready() -> void:
	_build_environment()
	_build_city()
	_build_player()
	_build_hud()
	_show_message("NIGHT CITY  •  EXPLORE THE STREETS")

func _build_environment() -> void:
	var world := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_mat := ProceduralSkyMaterial.new()
	sky_mat.sky_top_color = Color(0.025, 0.045, 0.10)
	sky_mat.sky_horizon_color = Color(0.22, 0.16, 0.22)
	sky_mat.ground_bottom_color = Color(0.025, 0.025, 0.04)
	sky_mat.ground_horizon_color = Color(0.12, 0.10, 0.13)
	sky.sky_material = sky_mat
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.48, 0.54, 0.72)
	env.ambient_light_energy = 0.65
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	world.environment = env
	add_child(world)

	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48, -28, 0)
	sun.light_color = Color(0.72, 0.78, 1.0)
	sun.light_energy = 0.55
	add_child(sun)

func _build_city() -> void:
	var ground := _make_box(Vector3(CITY_BLOCKS * BLOCK_SIZE + 90, 1, CITY_BLOCKS * BLOCK_SIZE + 90), Color(0.10, 0.12, 0.15))
	ground.position.y = -0.55
	add_child(ground)
	for x in range(CITY_BLOCKS):
		for z in range(CITY_BLOCKS):
			var center := Vector3((x - CITY_BLOCKS / 2.0) * BLOCK_SIZE, 0, (z - CITY_BLOCKS / 2.0) * BLOCK_SIZE)
			_add_road(center.x, center.z)
			_add_block_buildings(center, x, z)
	_add_street_lights()

func _add_road(cx: float, cz: float) -> void:
	var road_x := _make_box(Vector3(BLOCK_SIZE, 0.12, 12.0), Color(0.055, 0.065, 0.08))
	road_x.position = Vector3(cx, 0.03, cz)
	add_child(road_x)
	var road_z := _make_box(Vector3(12.0, 0.12, BLOCK_SIZE), Color(0.055, 0.065, 0.08))
	road_z.position = Vector3(cx, 0.035, cz)
	add_child(road_z)
	var stripe := _make_box(Vector3(BLOCK_SIZE - 2, 0.035, 0.22), Color(0.85, 0.72, 0.34))
	stripe.position = Vector3(cx, 0.11, cz)
	add_child(stripe)

func _add_block_buildings(center: Vector3, bx: int, bz: int) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = int((bx + 1) * 9176 + (bz + 1) * 431)
	var palette := [Color(0.20, 0.25, 0.34), Color(0.30, 0.25, 0.29), Color(0.17, 0.30, 0.34), Color(0.32, 0.31, 0.34), Color(0.24, 0.28, 0.31)]
	for i in range(4):
		var width := rng.randf_range(7.0, 10.0)
		var depth := rng.randf_range(7.0, 10.0)
		var height := rng.randf_range(10.0, 34.0)
		var offset := Vector3(rng.randf_range(-9.0, 9.0), height * 0.5, rng.randf_range(-9.0, 9.0))
		if abs(offset.x) < 6.0:
			offset.x = sign(offset.x + 0.01) * 7.0
		if abs(offset.z) < 6.0:
			offset.z = sign(offset.z + 0.01) * 7.0
		var building := _make_box(Vector3(width, height, depth), palette[rng.randi_range(0, palette.size() - 1)])
		building.position = center + offset
		add_child(building)
		_add_windows(building.position, width, height, depth, rng)

func _add_windows(origin: Vector3, width: float, height: float, depth: float, rng: RandomNumberGenerator) -> void:
	var window_mat := _material(Color(0.95, 0.67, 0.28), 0.0, 0.8)
	var rows := int(height / 3.2)
	for row in range(min(rows, 9)):
		for col in range(2):
			if rng.randf() < 0.38:
				continue
			var pane := MeshInstance3D.new()
			var mesh := BoxMesh.new()
			mesh.size = Vector3(1.05, 0.85, 0.08)
			pane.mesh = mesh
			pane.material_override = window_mat
			pane.position = origin + Vector3((col - 0.5) * width * 0.48, -height * 0.5 + 2.2 + row * 3.0, depth * 0.5 + 0.05)
			add_child(pane)

func _add_street_lights() -> void:
	for x in range(CITY_BLOCKS):
		for z in range(CITY_BLOCKS):
			var p := Vector3((x - CITY_BLOCKS / 2.0) * BLOCK_SIZE + 12, 0, (z - CITY_BLOCKS / 2.0) * BLOCK_SIZE + 12)
			var pole := _make_box(Vector3(0.18, 5.5, 0.18), Color(0.12, 0.14, 0.18))
			pole.position = p + Vector3(0, 2.75, 0)
			add_child(pole)
			var lamp := OmniLight3D.new()
			lamp.position = p + Vector3(0, 5.3, 0)
			lamp.light_color = Color(1.0, 0.66, 0.34)
			lamp.light_energy = 1.2
			lamp.omni_range = 12.0
			add_child(lamp)

func _build_player() -> void:
	player = CharacterBody3D.new()
	player.name = "Player"
	player.position = Vector3(0, 1.2, 0)
	var shape := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.48
	capsule.height = 1.9
	shape.shape = capsule
	player.add_child(shape)
	var body := MeshInstance3D.new()
	var mesh := CapsuleMesh.new()
	mesh.radius = 0.48
	mesh.height = 1.9
	body.mesh = mesh
	body.material_override = _material(Color(0.12, 0.68, 0.78))
	player.add_child(body)
	add_child(player)
	camera = Camera3D.new()
	camera.current = true
	camera.position = Vector3(0, 5.2, 9.5)
	camera.fov = 72
	add_child(camera)
	_update_camera(0.0)

func _build_hud() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	hud = Label.new()
	hud.position = Vector2(28, 24)
	hud.add_theme_font_size_override("font_size", 24)
	hud.add_theme_color_override("font_color", Color(0.92, 0.94, 1.0))
	hud.text = "NIGHT CITY  |  FREE ROAM"
	layer.add_child(hud)
	var help := Label.new()
	help.anchor_left = 0.0
	help.anchor_top = 1.0
	help.anchor_right = 1.0
	help.anchor_bottom = 1.0
	help.offset_left = 24
	help.offset_top = -54
	help.offset_right = -24
	help.offset_bottom = -12
	help.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	help.add_theme_font_size_override("font_size", 18)
	help.add_theme_color_override("font_color", Color(0.85, 0.88, 0.95))
	help.text = "PC: WASD / Arrows to move • Mouse drag to look | MOBILE: drag left side to move, right side to look"
	layer.add_child(help)

func _make_box(size: Vector3, color: Color) -> StaticBody3D:
	var body := StaticBody3D.new()
	var mesh_instance := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh_instance.mesh = mesh
	mesh_instance.material_override = _material(color)
	body.add_child(mesh_instance)
	var collision := CollisionShape3D.new()
	var box := BoxShape3D.new()
	box.size = size
	collision.shape = box
	body.add_child(collision)
	return body

func _material(color: Color, metallic: float = 0.0, emission: float = 0.0) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.metallic = metallic
	if emission > 0.0:
		mat.emission_enabled = true
		mat.emission = color
		mat.emission_energy_multiplier = emission
	return mat

func _show_message(value: String) -> void:
	if hud:
		hud.text = value
	message_timer = 3.0

func _unhandled_input(event: InputEvent) -> void:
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

func _physics_process(delta: float) -> void:
	if message_timer > 0.0:
		message_timer -= delta
		if message_timer <= 0.0:
			hud.text = "NIGHT CITY  |  FREE ROAM"
	var input_vector := Vector2.ZERO
	input_vector.x = float(Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT)) - float(Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT))
	input_vector.y = float(Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN)) - float(Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP))
	if touch_vector.length() > 0.12:
		input_vector = touch_vector
	input_vector = input_vector.limit_length()
	var forward := Vector3(sin(camera_yaw), 0, cos(camera_yaw))
	var right := Vector3(forward.z, 0, -forward.x)
	var direction := (right * input_vector.x + forward * input_vector.y).normalized()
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

func _update_camera(delta: float) -> void:
	if not camera or not player:
		return
	var behind := Vector3(sin(camera_yaw), 0, cos(camera_yaw)) * 9.0
	var desired := player.global_position + Vector3(0, 5.0, 0) + behind
	if delta <= 0.0:
		camera.global_position = desired
	else:
		camera.global_position = camera.global_position.lerp(desired, min(1.0, delta * 6.0))
	camera.look_at(player.global_position + Vector3(0, 1.0, 0), Vector3.UP)
