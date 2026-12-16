extends SceneTree

# godot --headless --fixed-fps 60 --script res://tests/godot/enemy_pacing.gd
func _initialize():
	run.call_deferred()

func run():
	var game = load("res://scenes/main.tscn").instantiate()
	root.add_child(game)
	var manager = get_first_node_in_group("wave_manager")
	manager.call("StartWave", 9)
	manager.set_process(false)
	for i in range(8):
		manager.call("SpawnEnemy")
	paused = false
	var shots := {}
	var last := -100
	var peak := 0
	var gap := 999
	for tick in range(480):
		await physics_frame
		var active = get_nodes_in_group("regular_enemy_shots")
		peak = maxi(peak, active.size())
		for shot in active:
			if shots.has(shot.get_instance_id()): continue
			shots[shot.get_instance_id()] = true
			gap = mini(gap, tick - last)
			last = tick
			# Hold the first four in flight to exercise the cap, then release them.
			if tick < 180: shot.set_physics_process(false)
		if tick == 180:
			for shot in active: shot.queue_free()
	print("Shots: ", shots.size(), ", peak: ", peak, ", minimum gap in ticks: ", gap)
	quit(0 if shots.size() > 4 and peak <= 4 and gap >= 11 else 1)
