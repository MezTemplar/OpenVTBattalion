extends SceneTree

var space: PhysicsDirectSpaceState3D
var failed := false
var vehicle: RID

func _initialize():
    run.call_deferred()

func sample(x: float, z: float, road := false) -> float:
    var query := PhysicsRayQueryParameters3D.create(Vector3(x, 100, z), Vector3(x, -1, z))
    query.exclude = [vehicle]
    var hit := space.intersect_ray(query)
    if hit.is_empty() or hit.normal.y <= 0.708 or hit.position.y <= 0 or (road and abs(hit.position.y - 6) > 0.01):
        if not failed:
            push_error("Unexpected surface at %s: %s" % [Vector2(x, z), hit])
        failed = true
        return 0
    return hit.position.y

func run():
    var scene = load("res://scenes/worlds/NiwahamaCanyon.tscn").instantiate()
    root.add_child(scene)
    await physics_frame
    await physics_frame
    var vt = scene.get_node("VT")
    space = vt.get_world_3d().direct_space_state
    vt.position = Vector3(300, 70, 100)
    vt.velocity = Vector3.RIGHT * 10
    scene.Reset()
    if vt.position != Vector3(0, 6, 1080) or not vt.velocity.is_zero_approx():
        push_error("Beach reset failed")
        failed = true
    vehicle = vt.get_rid()
    await physics_frame
    if not "Gear N" in scene.get_node("Interface/Panel/Status").text:
        push_error("Expected Neutral after reset")
        failed = true
    var peak := 0.0
    for x in range(-1120, 1121, 16):
        for z in range(-960, 961, 16):
            peak = maxf(peak, sample(x, z))
    if peak < 15:
        push_error("Missing off-road relief")
        failed = true
    for offset in [-12, 0, 12]:
        for z in range(-800, 1081, 8):
            sample(offset, z, true)
        for side in [-1, 1]:
            for x in range(-480, 481, 8):
                sample(x, side * (800 + offset), true)
            for z in range(-400, 401, 8):
                sample(side * (880 + offset), z, true)
            for end in [-1, 1]:
                for degree in range(91):
                    var arc: Vector2 = Vector2.from_angle(deg_to_rad(degree)) * (400 + offset)
                    sample(side * (480 + arc.x), end * (400 + arc.y), true)
    if not failed:
        print("Niwahama: dry core, relief, loop, spur and reset passed")
    quit(1 if failed else 0)
