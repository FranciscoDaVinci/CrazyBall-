using UnityEngine;

public class SpikeLaunch : MonoBehaviour
{
    [SerializeField] float force = 12f;
    [SerializeField] Vector3 pushDirection = new Vector3(0f, 1f, -1f);

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.transform.CompareTag("Ball_Normal") || collision.transform.CompareTag("Ball_Fast"))
        {
            GameRespawn.MarkDanger();
            Rigidbody rb = collision.transform.GetComponent<Rigidbody>();

            if (rb != null)
            {
                rb.angularVelocity = Vector3.zero;
                rb.velocity = pushDirection.normalized * force;
            }
        }
    }
}
