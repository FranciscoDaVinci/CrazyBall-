using UnityEngine;

public class ParedInput : MonoBehaviour
{
    public Controller controller;

    public void OnTriggerEnter(Collider other)
    {
        if (!IsPlayerBall(other))
            return;

        if (other.transform.name == "SpikeState")
            controller.WallOff1();
        else
            controller.WallOn1();
    }

    public void OnTriggerStay(Collider other)
    {
        if (!IsPlayerBall(other))
            return;

        if (other.transform.name == "SpikeState")
            controller.WallOff1();
        else
            controller.WallOn1();
    }

    public void OnTriggerExit(Collider other)
    {
        if (!IsPlayerBall(other))
            return;

        controller.WallOff1();
    }

    static bool IsPlayerBall(Collider other)
    {
        return other.CompareTag("Player")
            || other.CompareTag("Ball_Normal")
            || other.CompareTag("Ball_Fast")
            || other.CompareTag("Ball_Heavy");
    }
}
