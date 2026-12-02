using UnityEngine;

public class ParedInput2 : MonoBehaviour
{
    public Controller controller;

    public void OnTriggerEnter(Collider other)
    {
        if (!IsPlayerBall(other))
            return;

        if (other.transform.name == "PlayerBounce")
            controller.WallOff2();
        else
            controller.WallOn2();
    }

    public void OnTriggerStay(Collider other)
    {
        if (!IsPlayerBall(other))
            return;

        if (other.transform.name == "PlayerBounce")
            controller.WallOff2();
        else
            controller.WallOn2();
    }

    public void OnTriggerExit(Collider other)
    {
        if (!IsPlayerBall(other))
            return;

        controller.WallOff2();
    }

    static bool IsPlayerBall(Collider other)
    {
        return other.CompareTag("Player")
            || other.CompareTag("Ball_Normal")
            || other.CompareTag("Ball_Fast")
            || other.CompareTag("Ball_Heavy");
    }
}
