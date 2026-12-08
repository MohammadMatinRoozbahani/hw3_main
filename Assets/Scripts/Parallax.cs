using UnityEngine;

public class Parallax : MonoBehaviour
{
    [SerializeField] Transform next;
    [SerializeField, Min(0f)] float speed;

    Vector3 start;
    Vector3 nextStart;
    float height;
    float offset;

    void Awake()
    {
        start = transform.localPosition;
        nextStart = next.localPosition;
        height = Mathf.Abs(nextStart.y - start.y);
    }

    void LateUpdate()
    {
        if (height <= 0 || Time.deltaTime <= 0)
            return;

        offset = Mathf.Repeat(offset + speed * Time.deltaTime, height);
        Vector3 scroll = Vector3.down * offset;
        transform.localPosition = start + scroll;
        next.localPosition = nextStart + scroll;
    }
}
