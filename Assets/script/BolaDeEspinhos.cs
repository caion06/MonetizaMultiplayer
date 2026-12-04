using Fusion;
using UnityEngine;

public class BolaDeEspinhos : NetworkBehaviour
{
    public SliderJoint2D sliderJoint2D;
    public JointMotor2D temp;

    // Substitui o Start: só o host controla o motor da junta
    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            temp = sliderJoint2D.motor;
        }
    }

    // Substitui o Update: a física roda no tick de rede, só no host
    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority) return;

        if (sliderJoint2D.limitState == JointLimitState2D.LowerLimit)
        {
            temp.motorSpeed = 4f;
            sliderJoint2D.motor = temp;
        }
        if (sliderJoint2D.limitState == JointLimitState2D.UpperLimit)
        {
            temp.motorSpeed = -4f;
            sliderJoint2D.motor = temp;
        }
    }
}