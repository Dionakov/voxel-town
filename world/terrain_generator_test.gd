@tool
extends EditorScript


func _run() -> void:
	var generator = TerrainGenerator.new(0)
	var generate = generator.generate.bind(Vector3i(0, 4, 0))
	var times: Array[int] = []
	times.resize(500)
	for i in 500:
		var generated: Utils.CallDuration = Utils.duration(generate)
		times[i] = generated.us
	print("Generated 500 chunks in an average of %.3fms per chunk" % (Utils.average(times) / 1000.0))
