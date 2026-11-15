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
	Block pos: {_player_block_position}
	Chunk pos: {_player_chunk_position}
	Target: {_player_target}"

var _fps: int = -1
var _vertices: int = -1
var _faces: int = -1
var _mesh_build_time_us: int = -1
var _collision_build_time_us: int = -1
var _selected_block_type: String = "?"
var _player_world_position: Vector3 = Vector3():
	set(position):
		_player_world_position = Vector3(Vector3i(position * 100) / 100)
		_player_block_position = World._to_local_position(position)
		_player_chunk_position = World._to_chunk_position(position)
var _player_block_position: Vector3 = Vector3()
			
var _player_chunk_position: Vector3 = Vector3()
var _player_target: String = "?"

var _player: Node3D
var _world: World

func _ready() -> void:
	_update_text()

func _process(delta: float) -> void:
	self._fps = Engine.get_frames_per_second()
	if visible:
		_update_text()

func _physics_process(delta: float) -> void:
	if _player:
		self._player_world_position = _player.global_position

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
		
	_player_target = "%s at %s, normal %s" % [BlockRegistry.get_type(_world.get_block(target.position)).name, target.position, target.normal]


func _on_world_built(world: World) -> void:
	_world = world


func _on_player_ready() -> void:
	_player = get_tree().current_scene.get_node("Player")
