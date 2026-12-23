@tool
class_name ChunkMesher extends Object
## Turns a chunk's blocks into mesh arrays. Pure data, safe on a worker thread: no Resource or
## server calls.

## Two leaf blocks side by side share one face instead of two: the canopy still looks full, with
## half the triangles inside it. By face, 1 or 0.
const IS_FACE_DRAWN_INSIDE_LEAVES: PackedByteArray = [1, 0, 1, 0, 1, 0]

## One number per column of ChunkData.blocks, padding included. Bit 0 is the lowest block.
class ColumnMasks:
	var opaque: PackedInt32Array = PackedInt32Array()
	var see_through: PackedInt32Array = PackedInt32Array()

	func _init() -> void:
		opaque.resize(ChunkData.DATA_SIZE * ChunkData.DATA_SIZE)
		see_through.resize(ChunkData.DATA_SIZE * ChunkData.DATA_SIZE)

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
	var visible_masks: PackedInt32Array = _find_visible_blocks(blocks, opaque)
	for z: int in ChunkData.CHUNK_SIZE:
		for x: int in ChunkData.CHUNK_SIZE:
			var visible_mask: int = visible_masks[x + z * ChunkData.CHUNK_SIZE]
			if visible_mask == 0:
				continue
			var column_index: int = ChunkData.coords_to_index(Vector3i(x, 0, z))
			for y: int in ChunkData.CHUNK_SIZE:
				if (visible_mask >> y) & 1 == 0:
					continue
				var index: int = column_index + y
				var block_id: int = blocks[index]
				if chunk_meshed[block_id] == 0:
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
					var is_hidden: bool = opaque[neighbor_id] == 1
					var is_inside_leaves: bool = neighbor_id == block_id
					if not is_hidden and (not is_inside_leaves or IS_FACE_DRAWN_INSIDE_LEAVES[face] == 1):
						cubes.add_face(Vector3(x, y, z), index, face, face_layers[layers_start + face])

	return ChunkSurfaces.new(cubes.to_arrays(), plants.to_arrays(), water.to_arrays())

## One number per column of the chunk (x + z * CHUNK_SIZE). Bit y is 1 where a block may have a face
## to draw: opaque blocks buried in opaque ones and air are left out. Testing a whole column with
## a few bit operations is much faster than looking at the 6 neighbors of each block.
static func _find_visible_blocks(blocks: PackedByteArray, opaque: PackedByteArray) -> PackedInt32Array:
	return _remove_buried_blocks(_read_columns(blocks, opaque))

static func _read_columns(blocks: PackedByteArray, opaque: PackedByteArray) -> ColumnMasks:
	var masks: ColumnMasks = ColumnMasks.new()
	var index: int = 0
	for column: int in masks.opaque.size():
		var opaque_mask: int = 0
		var see_through_mask: int = 0
		for bit: int in ChunkData.DATA_SIZE:
			var block_id: int = blocks[index + bit]
			if block_id == BlockRegistry.AIR_ID:
				continue
			if opaque[block_id] == 1:
				opaque_mask |= 1 << bit
			else:
				see_through_mask |= 1 << bit
		masks.opaque[column] = opaque_mask
		masks.see_through[column] = see_through_mask
		index += ChunkData.DATA_SIZE
	return masks

## Drops the padding too: only the chunk's own blocks are left.
static func _remove_buried_blocks(masks: ColumnMasks) -> PackedInt32Array:
	var size: int = ChunkData.DATA_SIZE
	var opaque_masks: PackedInt32Array = masks.opaque
	var visible_masks: PackedInt32Array = PackedInt32Array()
	visible_masks.resize(ChunkData.CHUNK_SIZE * ChunkData.CHUNK_SIZE)
	const OWN_BLOCKS: int = (1 << ChunkData.CHUNK_SIZE) - 1
	for z: int in ChunkData.CHUNK_SIZE:
		for x: int in ChunkData.CHUNK_SIZE:
			var column: int = x + ChunkData.PAD_SIZE + (z + ChunkData.PAD_SIZE) * size
			var here: int = opaque_masks[column]
			var around: int = opaque_masks[column - 1] & opaque_masks[column + 1] & opaque_masks[column - size] & opaque_masks[column + size]
			var buried: int = around & (here >> 1) & (here << 1)
			visible_masks[x + z * ChunkData.CHUNK_SIZE] = ((here & ~buried) | masks.see_through[column]) >> ChunkData.PAD_SIZE & OWN_BLOCKS
	return visible_masks
