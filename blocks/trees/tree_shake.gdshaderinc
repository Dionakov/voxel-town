// The tree that shakes, as a box. TreeShake.cs sets these.
global uniform vec3 shaken_tree_start;
global uniform vec3 shaken_tree_end;
// How far the top of the tree is from its place, along x and z, in blocks.
global uniform vec2 shaken_tree_offset;

// How far a corner of a block moves. The foot of the tree stays in place, and the top moves most.
vec3 get_tree_shake(vec3 world_position) {
	const float margin = 0.01;
	if (any(lessThan(world_position, shaken_tree_start - margin)) || any(greaterThan(world_position, shaken_tree_end + margin))) {
		return vec3(0.0);
	}
	float height = (world_position.y - shaken_tree_start.y) / max(shaken_tree_end.y - shaken_tree_start.y, 1.0);
	return vec3(shaken_tree_offset.x, 0.0, shaken_tree_offset.y) * height;
}
