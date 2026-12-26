extends Control

var game: Node3D

func _draw() -> void:
	if game == null:
		return
	var grid: Array = game.get("maze")
	if grid.is_empty():
		return
	var size := minf(custom_minimum_size.x, custom_minimum_size.y)
	var cell_size := size / float(grid.size())
	draw_rect(Rect2(Vector2.ZERO, Vector2(size, size)), Color(0.025, 0.055, 0.075, 0.82), true)
	for z in range(grid.size()):
		for x in range(grid[z].size()):
			var wall: bool = grid[z][x]
			var color := Color(0.09, 0.20, 0.17, 0.96) if wall else Color(0.58, 0.70, 0.60, 0.9)
			draw_rect(Rect2(Vector2(x * cell_size, z * cell_size), Vector2(cell_size - 0.5, cell_size - 0.5)), color, true)
	_draw_marker(Vector2i(19, 19), cell_size, Color(0.12, 0.88, 1.0))
	if is_instance_valid(game.get("player")):
		var p: Vector2i = game.call("_world_to_cell", game.get("player").global_position)
		_draw_marker(p, cell_size, Color(0.35, 1.0, 0.65))
	if is_instance_valid(game.get("guardian")):
		var g: Vector2i = game.call("_world_to_cell", game.get("guardian").global_position)
		_draw_marker(g, cell_size, Color(1.0, 0.22, 0.20))

func _draw_marker(cell: Vector2i, cell_size: float, color: Color) -> void:
	var center := (Vector2(cell) + Vector2(0.5, 0.5)) * cell_size
	draw_circle(center, maxf(2.2, cell_size * 0.34), color)
