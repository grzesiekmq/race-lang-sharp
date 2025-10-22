using BulletSharp;
using rgn.Physics;
namespace rgn
{
    public class Wheel
    {

        public float radius;
        public float angularVel;
        private Rigid rigid;
        private float Fx;
        private float engineTorque;
        private float inertia;
        private float mass = 20f;
       public void ApplyEngineTorque(float torque)
       {
           RigidBodyConstructionInfo ci = new RigidBodyConstructionInfo(mass, new DefaultMotionState(),
               new CylinderShape(0.5f, 0.5f, 0.5f));
            rigid = new Rigid(ci);
            engineTorque = torque;
            Fx = engineTorque / radius;
            rigid.AddForce(Fx);
        }

       public void Update(float dt)
        {
            
           angularVel += (engineTorque / inertia) * dt;
        }
    }
}