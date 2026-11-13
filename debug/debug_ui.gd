@tool
class_name DebugUi extends CanvasLayer

const text_template: String = \
	"FPS: {_fps}
	Faces: {_faces}
	Vertices: {_vertices}
	Mesh build time: {_mesh_build_time_us}us
	Collision build time: {_collision_build_time_us}us"

var _fps: int = -1
var _vertices: int = -1
var _faces: int = -1
var _mesh_build_time_us: int = -1
var _collision_build_time_us: int = -1

func _ready() -> void:
	_update_text()

func _process(delta: float) -> void:
	self._fps = int(1 / delta)
	_update_text()

func _update_text() -> void:
	$Label.text = text_template.format(self)

func _on_chunk_collision_built(time_us: int) -> void:
	self._collision_build_time_us = time_us

func _on_chunk_mesh_built(time_us: int, vertices: int, faces: int) -> void:
	self._mesh_build_time_us = time_us
	self._vertices = vertices
	self._faces = faces
