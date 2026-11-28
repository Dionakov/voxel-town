@abstract class_name ChunkJob extends RefCounted

const CHUNK_SCENE: PackedScene = preload("res://world/chunk.scn")

enum Type { GENERATE, MESH, GENERATE_AND_MESH }

var type: Type
var task_id: int
var chunk: ChunkEntry
var result: Variant
var duration_us: int

@abstract func run() -> void

func measure_run() -> void:
	var start_time: int = Time.get_ticks_usec()
	run()
	duration_us = Time.get_ticks_usec() - start_time

class Generate extends ChunkJob:
	var terrain_generator: TerrainGenerator

	@warning_ignore("shadowed_variable")
	func _init(terrain_generator: TerrainGenerator):
		self.type = Type.GENERATE
		self.terrain_generator = terrain_generator
		
	
	func run() -> void:
		result = terrain_generator.generate(chunk.position)

class MeshNode extends ChunkJob:
	func _init():
		type = Type.MESH

	func run() -> void:
		var chunk_node: Chunk = CHUNK_SCENE.instantiate() 
		chunk_node.rebuild(chunk.data)
		result = chunk_node

# Initial load 
class GenerateAndMesh extends ChunkJob:
	var terrain_generator: TerrainGenerator

	@warning_ignore("shadowed_variable")
	func _init(terrain_generator: TerrainGenerator):
		type = Type.GENERATE_AND_MESH
		self.terrain_generator = terrain_generator

	func run() -> void:
		var chunk_entry: ChunkEntry = ChunkEntry.new(chunk.position)
		result = chunk_entry
		result.data = terrain_generator.generate(chunk.position)

		if result.needs_mesh():
			var chunk_node: Chunk = CHUNK_SCENE.instantiate() 
			chunk_node.rebuild(chunk_entry.data)
			result.node = chunk_node
