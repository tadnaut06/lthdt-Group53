extends SceneTree

# Graphical benchmark. No end-of-match recording, no simulated frame clock.
func _initialize():
	run.call_deferred()

func run():
	var scene = load("res://scenes/main.tscn")
	var baseline = -1
	var failed = false
	for i in range(20):
		var game = scene.instantiate()
		root.add_child(game)
		var manager = get_first_node_in_group("wave_manager")
		manager.call("StartWave", 9)
		manager.set_process(false)
		paused = false
		for j in range(8):
			manager.call("SpawnEnemy")
		await process_frame
		if i == 19:
			var start = Time.get_ticks_usec()
			var frames = 0
			var samples = []
			while Time.get_ticks_usec() - start < 10000000:
				var last = Time.get_ticks_usec()
				await process_frame
				samples.append(Time.get_ticks_usec() - last)
				frames += 1
			samples.sort()
			print("BENCH display=", DisplayServer.get_name(), " avgFPS=", snappedf(frames * 1000000.0 / (Time.get_ticks_usec() - start), 0.1), " p95ms=", samples[int(frames * 0.95)] / 1000.0)
		game.free()
		await process_frame
		var nodes = get_node_count()
		if baseline == -1: baseline = nodes
		if nodes != baseline: failed = true
		print("CYCLE ", i+1, " nodes=", nodes, " static_bytes=", OS.get_static_memory_usage())
	quit(1 if failed else 0)
