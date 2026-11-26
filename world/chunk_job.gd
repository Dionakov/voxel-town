@abstract class_name ChunkJob extends RefCounted

const CHUNK_SCENE: PackedScene = preload("res://world/chunk.scn")

var task_id: int
var chunk: ChunkEntry
var result: Variant

@abstract func run() -> void

class Generate extends ChunkJob:
	var terrain_generator: TerrainGenerator

	@warning_ignore("shadowed_variable")
	func _init(terrain_generator: TerrainGenerator):
		self.terrain_generator = terrain_generator
		
	
	func run() -> void:
		result = terrain_generator.generate(chunk.position)

class MeshNode extends ChunkJob:
	func run() -> void:
		var chunk_node: Chunk = CHUNK_SCENE.instantiate() 
		chunk_node.rebuild(chunk.data)
		result = chunk_node

# Initial load 
class GenerateAndMesh extends ChunkJob:
	var terrain_generator: TerrainGenerator

	@warning_ignore("shadowed_variable")
	func _init(terrain_generator: TerrainGenerator):
		self.terrain_generator = terrain_generator

	func run() -> void:
		var chunk_entry: ChunkEntry = ChunkEntry.new(chunk.position)
		chunk_entry.data = terrain_generator.generate(chunk.position)

		var chunk_node: Chunk = CHUNK_SCENE.instantiate() 
		chunk_node.rebuild(chunk_entry.data)
		chunk_entry.node = chunk_node

		result = chunk_entry
