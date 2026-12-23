@tool
class_name ChunkSurfaces extends RefCounted
## What ChunkMesher built: one set of arrays per surface, each with its own material. Plain data,
## so a worker can hand it to the main thread. Arrays are indexed by Mesh.ARRAY_*, or empty.

var blocks: Array
var plants: Array
var water: Array

func _init(block_arrays: Array = [], plant_arrays: Array = [], water_arrays: Array = []) -> void:
	blocks = block_arrays
	plants = plant_arrays
	water = water_arrays

func is_empty() -> bool:
	return blocks.is_empty() and plants.is_empty() and water.is_empty()
