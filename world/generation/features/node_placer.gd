@tool
class_name NodePlacer extends RefCounted
## Resource nodes. 11.2: one hard-coded node, its footprint across four chunks. 11.5 replaces it.

const TEST_COLUMN: Vector2i = Vector2i(15, 15)

var _shape: TerrainShape
var _test_block_id: int

func _init(shape: TerrainShape) -> void:
	_shape = shape
	_test_block_id = BlockRegistry.get_node_block(&"copper", ResourceNodeType.Purity.PURE).id

## Draws every node touching the chunk over the terrain. Returns the anchors inside the chunk.
func place(canvas: ChunkCanvas, chunk_start: Vector3i) -> Array[Vector3i]:
	var anchors: Array[Vector3i] = []
	var local_anchor: Vector3i = _get_anchor(TEST_COLUMN) - chunk_start
	if ChunkData.is_inside_chunk(local_anchor):
		anchors.append(local_anchor)
	_draw(canvas, local_anchor, _test_block_id)
	return anchors

## The anchor of a node whose footprint starts at this column: on the lowest of its columns'
## surfaces, one block down (the bottom layer replaces the top ground blocks).
func _get_anchor(column: Vector2i) -> Vector3i:
	var ground: int = TerrainShape.MAX_HEIGHT + 1
	for dz: int in NodeFootprint.SIZE.z:
		for dx: int in NodeFootprint.SIZE.x:
			ground = mini(ground, _shape.get_surface_height(column.x + dx, column.y + dz))
	return Vector3i(column.x, ground - 1, column.y)

func _draw(canvas: ChunkCanvas, local_anchor: Vector3i, block_id: int) -> void:
	for cell: Vector3i in NodeFootprint.get_cells(local_anchor):
		canvas.force_put(cell, block_id if cell == local_anchor else BlockRegistry.NODE_FILLER_ID)
