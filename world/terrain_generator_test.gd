@tool
extends EditorScript


func _run() -> void:
	_benchmark()
	#_print_column_templates()

func _print_column_templates():
	TerrainGenerator.new(0) # builds the biomes' column templates
	var templates: Array[PackedByteArray] = BiomeRegistry.biomes[0].column_templates
	var output: Array[String] = []
	for h in templates[0].size():
		var line: String = "[b]%2d[/b] " % (h - 1) 
		for v in templates.size():
			var block: String = "%d " % templates[v][h]
			var is_neighbor = h == 0 or h == templates[0].size() - 1
			if is_neighbor:
				block = "[color=red]%s[/color]" % block
			else:
				block = "[color=green]%s[/color]" % block
			line += block
		output.push_front(line)

	for line in output:
		print_rich(line)


func _benchmark() -> void:
	var generator = TerrainGenerator.new(0)
	var generate = generator.generate.bind(Vector3i(0, 4, 0))
	var times: Array[int] = []
	times.resize(500)
	for i in 500:
		var generated: Utils.CallDuration = Utils.duration(generate)
		times[i] = generated.us
	print("Generated 500 chunks in an average of %.3fms per chunk" % (Utils.average(times) / 1000.0))
