extends SceneTree

# Run with godot --headless --script res://tests/godot/arenas.gd
var stress := "--stress" in OS.get_cmdline_user_args()
var failures := 0
var tiles: TileMapLayer

func _initialize():
	run.call_deferred()

func check(ok: bool, message: String):
	if not ok:
		failures += 1
		push_error(message)

func open_cell(c: Vector2i) -> bool:
	if not Rect2i(1, 1, 30, 30).has_point(c) or c == Vector2i(15, 28):
		return false
	return tiles.get_cell_source_id(c) == -1 or tiles.get_cell_atlas_coords(c).x == 3

func check_routes(wave: int):
	var queue := [Vector2i(12, 28)]
	var seen := {Vector2i(12, 28): true}
	while not queue.is_empty():
		var c: Vector2i = queue.pop_front()
		for d in [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]:
			var next: Vector2i = c + d
			if open_cell(next) and not seen.has(next):
				seen[next] = true
				queue.append(next)
	for p in [Vector2i(12,28), Vector2i(18,28), Vector2i(4,2), Vector2i(10,2),
			Vector2i(16,2), Vector2i(21,2), Vector2i(27,2), Vector2i(2,12), Vector2i(29,12)]:
		check(open_cell(p) and seen.has(p), "Wave %d: blocked spawn %s" % [wave,p])
	for x in range(1,31):
		for y in range(1,31):
			var p := Vector2i(x,y)
			check(not open_cell(p) or seen.has(p), "Wave %d: isolated %s" % [wave,p])
	print("Wave ",wave,": ",seen.size()," reachable cells")

func run():
	var game = load("res://scenes/main.tscn").instantiate()
	root.add_child(game)
	var manager = get_first_node_in_group("wave_manager")
	tiles = game.get_node("TileMapLayer")
	var player = game.get_node("playertank")
	for wave in range(1,11):
		for enemy in get_nodes_in_group("enemies"):
			enemy.free()
		if wave == 6:
			player.position = tiles.map_to_local(Vector2i(10,15))
		manager.call("StartWave",wave)
		if wave == 6:
			check(tiles.get_cell_atlas_coords(Vector2i(10,15)).x == 2, "River erased")
			check(open_cell(tiles.local_to_map(player.position)), "Player stuck in river")
			player.position = Vector2(200,456)
		check_routes(wave)
		var positions := {}
		var count = manager.get("EnemiesRemainingToSpawn")
		var limit: int = manager.get("ActiveEnemyLimit")
		check(limit > 0, "Invalid active enemy limit")
		if limit <= 0: break
		var regular := []
		for i in range(count):
			# Retire a regular unit at the cap. Keep the boss alive.
			if not stress and get_nodes_in_group("enemies").size() >= limit:
				if regular.is_empty():
					check(false, "No room for a regular enemy")
					break
				regular.pop_front().free()
			var previous = get_nodes_in_group("enemies")
			manager.call("SpawnEnemy")
			var current = get_nodes_in_group("enemies")
			if stress and current.size() == previous.size():
				# Saturation is allowed only if the queue is intact and can resume.
				check(manager.get("EnemiesRemainingToSpawn") == count - i, "Blocked spawn consumed queue")
				print("Wave ", wave, ": saturated at ", previous.size(), " enemies")
				if not regular.is_empty():
					regular.pop_front().free()
					previous = get_nodes_in_group("enemies")
					manager.call("SpawnEnemy")
					current = get_nodes_in_group("enemies")
			check(current.size() == previous.size()+1, "Wave %d: missed spawn" % wave)
			if current.size() == previous.size(): break
			regular.append(current.back())
			if not stress:
				check(current.size() <= limit, "Active cap exceeded")
			check(manager.get("EnemiesRemainingToSpawn") == count - i - 1, "Queue mismatch")
			var point = current.back().global_position
			positions[point] = true
			check(tiles.get_cell_source_id(tiles.local_to_map(point)) == -1, "Blocked spawn")
			for p in get_nodes_in_group("players"):
				check(point.distance_to(p.global_position) >= 96, "Spawn near player")
			for other in previous:
				check(point.distance_to(other.global_position) >= 48, "Spawn near enemy")
			check(point.distance_to(game.get_node("EagleBase").global_position) >= 160, "Spawn near base")
		check(manager.get("EnemiesRemainingToSpawn") == 0, "Wave queue not drained")
		print("Wave ", wave, ": ", positions.size(), " distinct enemy spawns")
	for x in range(13,18):
		for y in range(26,28):
			tiles.erase_cell(Vector2i(x,y))
	manager.call("RestoreBaseBricks",8)
	manager.call("BuildArena",3,true)
	var missing := 0
	for x in range(13,18):
		for y in range(26,31):
			if Vector2i(x,y) != Vector2i(15,28) and tiles.get_cell_source_id(Vector2i(x,y)) == -1:
				missing += 1
	check(missing == 2, "Expected exactly 2 missing bricks, got %d" % missing)
	print("Arena failures: ",failures)
	quit(1 if failures else 0)
