using UnityEngine;

public class BrakeCaliperFollow : MonoBehaviour
{
    [System.Serializable]
    public struct CaliperEntry
    {
        public Transform caliperTransform;
        public Transform wheelMesh;
        public WheelCollider wheelCollider;
        public bool isFrontWheel;
    }

    public PrometeoCarController car;
    public CaliperEntry[] calipers;

    Quaternion[] initialLocalRots;
    Vector3[] initialLocalOffsets;

    void Awake()
    {
        if (!car) car = GetComponentInParent<PrometeoCarController>();
        if (calipers == null) return;

        int n = calipers.Length;
        initialLocalRots = new Quaternion[n];
        initialLocalOffsets = new Vector3[n];

        for (int i = 0; i < n; i++)
        {
            var c = calipers[i];
            if (!c.caliperTransform) continue;

            initialLocalRots[i] = c.caliperTransform.localRotation;
            if (c.wheelMesh)
                initialLocalOffsets[i] = c.wheelMesh.parent
                    ? c.wheelMesh.parent.InverseTransformPoint(c.caliperTransform.position) - c.wheelMesh.parent.InverseTransformPoint(c.wheelMesh.position)
                    : c.caliperTransform.position - c.wheelMesh.position;
        }
    }

    void LateUpdate()
    {
        if (calipers == null || initialLocalRots == null) return;

        Transform carRoot = car ? car.transform : transform;

        for (int i = 0; i < calipers.Length; i++)
        {
            var c = calipers[i];
            if (!c.caliperTransform || !c.wheelMesh) continue;

            // Tekerlegin guncel pozisyonunu (ozellikle suspansiyon y) al, ancak tekerlegin yuvarlanma donusunu alma
            Vector3 wheelPos = c.wheelMesh.position;
            Quaternion parentRot = c.wheelMesh.parent ? c.wheelMesh.parent.rotation : carRoot.rotation;
            c.caliperTransform.position = wheelPos + parentRot * initialLocalOffsets[i];

            float steerDeg = (c.isFrontWheel && c.wheelCollider) ? c.wheelCollider.steerAngle : 0f;
            Quaternion steerRot = Quaternion.Euler(0f, steerDeg, 0f);
            c.caliperTransform.rotation = parentRot * steerRot * initialLocalRots[i];
        }
    }
}