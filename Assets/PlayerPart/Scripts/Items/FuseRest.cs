using UnityEngine;

namespace OutOfService
{
    /// <summary>퓨즈 모형을 받침면 위에 눕혀 얹음. 퓨즈(상자)가 옮겨지면 다시 맞춤.</summary>
    public class FuseRest : MonoBehaviour
    {
        public Transform model, box;
        public float radius = 0.045f;
        private Vector3 _lastPos = new Vector3(float.NaN, 0f, 0f);

        private void LateUpdate()
        {
            if (model == null || box == null || box.position == _lastPos) return;
            _lastPos = box.position;
            var col = box.GetComponent<Collider>();
            bool was = col != null && col.enabled;
            if (col != null) col.enabled = false;
            float y = box.position.y;
            if (Physics.Raycast(box.position + Vector3.up * 0.05f, Vector3.down, out RaycastHit hit, 0.8f, ~0, QueryTriggerInteraction.Ignore))
                y = hit.point.y + radius + 0.002f;
            if (col != null) col.enabled = was;
            model.position = new Vector3(box.position.x, y, box.position.z);
        }
    }
}
