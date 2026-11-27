using UnityEngine;

// Spins a flat mesh (like a cable made from a plane) around its long side so its face always
// points at the camera. The long side and the face direction are worked out from the mesh's
// size, so it works however the mesh was modelled, and it turns around the middle of the mesh
// even if the object's pivot is somewhere else.
[RequireComponent(typeof(MeshFilter))]
public class Billboard : MonoBehaviour
{
	Vector3 _axis;          // world-space long side; the mesh only turns around this
	Vector3 _center;        // world-space middle of the mesh
	Vector3 _startFaceDir;  // world-space face direction at start, perpendicular to _axis
	Vector3 _startPosition;
	Quaternion _startRotation;
	Transform _camera;

	void Start()
	{
		Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
		if (mesh == null)
		{
			enabled = false;
			return;
		}

		// Size of the mesh along each local axis, including the object's scale.
		Vector3 size = Vector3.Scale(mesh.bounds.size, transform.lossyScale);
		size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));

		Vector3 longSide = LargestAxis(size);
		Vector3 faceDir = SmallestAxis(size);

		// If the plane is one-sided, aim the side that is actually drawn at the camera.
		// (Mesh normals can only be read in builds if Read/Write is enabled on the model.)
		if (mesh.isReadable)
		{
			Vector3 normalSum = Vector3.zero;
			foreach (Vector3 normal in mesh.normals)
				normalSum += normal;
			if (Vector3.Dot(normalSum, faceDir) < 0f)
				faceDir = -faceDir;
		}

		_axis = transform.TransformDirection(longSide).normalized;
		_center = transform.TransformPoint(mesh.bounds.center);
		_startFaceDir = Vector3.ProjectOnPlane(transform.TransformDirection(faceDir), _axis).normalized;
		_startPosition = transform.position;
		_startRotation = transform.rotation;
	}

	void LateUpdate()
	{
		// The camera belongs to the player, which is spawned after the scene loads.
		if (_camera == null)
		{
			Camera main = Camera.main;
			if (main == null)
				return;
			_camera = main.transform;
		}

		Vector3 toCamera = Vector3.ProjectOnPlane(_camera.position - _center, _axis);
		if (toCamera.sqrMagnitude < 0.0001f)
			return;

		// Turn around the long side, through the middle of the mesh.
		Quaternion turn = Quaternion.AngleAxis(Vector3.SignedAngle(_startFaceDir, toCamera, _axis), _axis);
		transform.SetPositionAndRotation(_center + turn * (_startPosition - _center), turn * _startRotation);
	}

	static Vector3 LargestAxis(Vector3 size)
	{
		if (size.x >= size.y && size.x >= size.z)
			return Vector3.right;
		return size.y >= size.z ? Vector3.up : Vector3.forward;
	}

	static Vector3 SmallestAxis(Vector3 size)
	{
		if (size.x <= size.y && size.x <= size.z)
			return Vector3.right;
		return size.y <= size.z ? Vector3.up : Vector3.forward;
	}
}
