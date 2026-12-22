@tool
class_name ChunkMesher extends Object
## Turns a chunk's blocks into mesh arrays. Pure data, safe on a worker thread: no Resource or
## server calls.

## Two leaf blocks side by side share one face instead of two: the canopy still looks full, with
## half the triangles inside it.
const FACE_INSIDE_LEAVES: PackedByteArray = [1, 0, 1, 0, 1, 0]

## [face]: index offset, in ChunkData.blocks, of the block in front of the face (its air side).
static var _neighbor_offsets: PackedInt32Array

static func _static_init() -> void:
	_neighbor_offsets = PackedInt32Array()
	for normal: Vector3i in CubeFaces.NORMALS:
		_neighbor_offsets.append(ChunkData.index_offset(normal))

static func build(chunk_data: ChunkData, chunk_position: Vector3i = Vector3i.ZERO) -> ChunkSurfaces:
	var blocks: PackedByteArray = chunk_data.blocks
	var cubes: CubeEmitter = CubeEmitter.new(blocks)
	var plants: PlantEmitter = PlantEmitter.new(chunk_position)
	var water: WaterEmitter = WaterEmitter.new()

	# Locals: much faster than members or static lookups in the hot loop.
	var opaque: PackedByteArray = BlockRegistry.get_opaque_table()
	var chunk_meshed: PackedByteArray = BlockRegistry.get_chunk_meshed_table()
	var shapes: PackedByteArray = BlockRegistry.get_shape_table()
	var face_layers: PackedInt32Array = BlockRegistry.get_face_layer_table()
	var neighbor_offsets: PackedInt32Array = _neighbor_offsets

	# Only the chunk's own blocks are meshed. Their neighbors (and the AO ring, 1 more block
	# sideways) never leave the padding, so blocks[] is read directly, without bound checks.
	for z: int in ChunkData.CHUNK_SIZE:
		for x: int in ChunkData.CHUNK_SIZE:
			var column_index: int = ChunkData.coords_to_index(Vector3i(x, 0, z))
			for y: int in ChunkData.CHUNK_SIZE:
				var index: int = column_index + y
				var block_id: int = blocks[index]
				if block_id == BlockRegistry.AIR_ID or chunk_meshed[block_id] == 0:
					continue
				if shapes[block_id] == BlockType.Shape.CROSS:
					plants.add_plant(Vector3i(x, y, z), block_id)
					continue
				if shapes[block_id] == BlockType.Shape.LIQUID:
					water.add_block(Vector3i(x, y, z), blocks, index, neighbor_offsets)
					continue
				var layers_start: int = block_id * CubeFaces.COUNT
				for face: int in CubeFaces.COUNT:
					var neighbor_id: int = blocks[index + neighbor_offsets[face]]
					if opaque[neighbor_id] == 0 and (neighbor_id != block_id or FACE_INSIDE_LEAVES[face] == 1):
						cubes.add_face(Vector3(x, y, z), index, face, face_layers[layers_start + face])

	return ChunkSurfaces.new(cubes.to_arrays(), plants.to_arrays(), water.to_arrays())
