class_name NodeFootprint extends RefCounted
## The blocks a resource node covers: the anchor at the lowest corner (smallest x, y and z),
## fillers in the rest of the SIZE box.

const SIZE: Vector3i = Vector3i(2, 2, 2)

static func get_cells(anchor: Vector3i) -> Array[Vector3i]:
	var cells: Array[Vector3i] = []
	for y: int in SIZE.y:
		for z: int in SIZE.z:
			for x: int in SIZE.x:
				cells.append(anchor + Vector3i(x, y, z))
	return cells

## The anchor whose footprint contains block_position, or null. get_block(Vector3i) -> int.
## Nodes are always far apart, so the first anchor found is the right one.
static func find_anchor(block_position: Vector3i, get_block: Callable) -> Variant:
	var block_id: int = get_block.call(block_position)
	if not BlockRegistry.is_node_part(block_id):
		return null
	if block_id != BlockRegistry.NODE_FILLER_ID:
		return block_position
	for y: int in SIZE.y:
		for z: int in SIZE.z:
			for x: int in SIZE.x:
				var candidate: Vector3i = block_position - Vector3i(x, y, z)
				var candidate_id: int = get_block.call(candidate)
				if candidate_id != BlockRegistry.NODE_FILLER_ID and BlockRegistry.is_node_part(candidate_id):
					return candidate
	return null
