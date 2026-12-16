extends SceneTree

func _initialize():
	run.call_deferred()

func run():
	var game = load("res://scenes/main.tscn").instantiate()
	root.add_child(game)
	var manager = get_first_node_in_group("wave_manager")
	manager.set_process(false)
	var worst := 0
	var failed := 0
	for wave in [1, 3, 5, 6, 8, 9, 10]:
		manager.call("StartWave", wave)
		for enemy in get_nodes_in_group("enemies"):
			enemy.free()
		paused = false
		await physics_frame
		var units := []
		var anchors := []
		var waits := [0, 0, 0, 0]
		for i in range(4):
			manager.call("SpawnEnemy")
			assert(get_nodes_in_group("enemies").size() == i + 1)
			var unit = get_nodes_in_group("enemies").back()
			unit.call("SetAiType", i)
			unit.set("BulletScene", null)
			units.append(unit)
			anchors.append(unit.position)
		for tick in range(360):
			await physics_frame
			for i in range(4):
				if units[i].position.distance_to(anchors[i]) >= 4:
					anchors[i] = units[i].position
					waits[i] = 0
				else:
					waits[i] += 1
					worst = maxi(worst, waits[i])
					if waits[i] == 120:
						print("STALL ", wave, " ", i, " ", anchors[i])
						failed += 1
		for unit in units:
			unit.free()
	print("Mobility: longest wait ", worst, " ticks, stalls ", failed)
	quit(1 if failed else 0)
