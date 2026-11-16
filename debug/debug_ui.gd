@tool
class_name DebugUi extends CanvasLayer

const text_template: String = \
	"FPS: {_fps}
	Faces: {_faces}
	Vertices: {_vertices}
	Mesh build time: {_mesh_build_time_us}us
	Collision build time: {_collision_build_time_us}us
	Selected block: {_selected_block_type}
	World pos: {_player_world_position}
	Local pos: {_player_local_position}
	Chunk pos: {_player_chunk_position}
	Target: {_player_target}"

var _fps: int = -1
var _vertices: int = -1
var _faces: int = -1
var _mesh_build_time_us: int = -1
var _collision_build_time_us: int = -1
var _selected_block_type: String = "?"
var _player_world_position: String = ""
var _player_local_position: Vector3 = Vector3()
var _player_chunk_position: Vector3 = Vector3()
var _player_target: String = "?"

@export var player: Player

var _world: World

func _ready() -> void:
	_update_text()

func _process(_delta: float) -> void:
	self._fps = round(Engine.get_frames_per_second())
	if visible:
		_update_text()

func _physics_process(_delta: float) -> void:
	if player:
		var world_pos = player.global_position
		_player_world_position = "(%.2f, %.2f, %.2f)" % [world_pos.x, world_pos.y, world_pos.z]
		_player_local_position = World.to_local_position(world_pos)
		_player_chunk_position = World.to_chunk_position(world_pos)

func _update_text() -> void:
	$Label.text = text_template.format(self)

func _input(event: InputEvent) -> void:
	if event.is_action_pressed("toggle_debug"):
		visible = not visible

func _on_chunk_collision_built(time_us: int) -> void:
	self._collision_build_time_us = time_us

func _on_chunk_mesh_built(time_us: int, vertices: int, faces: int) -> void:
	self._mesh_build_time_us = time_us
	self._vertices = vertices
	self._faces = faces


func _on_player_new_selected_block(block_type: int) -> void:
	_selected_block_type = BlockRegistry.get_type(block_type).name


func _on_player_new_look_target(target: VoxelRaycast.Hit) -> void:
	if not _world:
		return
	if target.no_hit:
		_player_target = "None"
		return
		
	_player_target = "%s at %s, normal %s, distance %.2f" % [BlockRegistry.get_type(_world.get_block(target.position)).name, target.position, target.normal, target.distance]


func _on_world_built(world: World) -> void:
	_world = world
