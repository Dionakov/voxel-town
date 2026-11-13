@tool
class_name DebugUi extends CanvasLayer

const text_template: String = \
	"FPS: {fps}
	Faces: {faces}
	Vertices: {vertices}
	Mesh build time: {mesh_build_time_ms}ms
	Collision build time: {collision_build_time_ms}ms"

var fps: int = -1
var vertices: int = -1
var faces: int = -1
var mesh_build_time_ms: int = -1
var collision_build_time_ms: int = -1

func _ready() -> void:
	_update_text()

func _process(delta: float) -> void:
	self.fps = 1 / delta
	_update_text()

func _update_text() -> void:
	$Label.text = text_template.format(self)

func _on_chunk_collision_built(time_ms: int) -> void:
	self.collision_build_time_ms = time_ms

func _on_chunk_mesh_built(time_ms: int, vertices: int, faces: int) -> void:
	self.mesh_build_time_ms = time_ms
	self.vertices = vertices
	self.faces = faces
