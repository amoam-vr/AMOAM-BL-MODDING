using Il2CppSLZ.Marrow;
using UnityEngine;

namespace AMachineOnAMission.Extra
{
    internal class ModifiedServo
    {
        public Servo servo;
        public JointDrive oldAXDrive;
        public JointDrive oldAYZDrive;
        public JointDrive oldXDrive;
        public JointDrive oldYDrive;
        public JointDrive oldZDrive;

        public ModifiedServo(Servo target)
        {
            servo = target;
            oldAXDrive = target.angularXDriveBase;
            oldAYZDrive = target.angularYZDriveBase;
            oldXDrive = target.xDriveBase;
            oldYDrive = target.yDriveBase;
            oldZDrive = target.zDriveBase;
        }

        public void Reset()
        {
            servo.angularXDriveBase = oldAXDrive;
            servo.angularYZDriveBase = oldAYZDrive;
            servo.xDriveBase = oldXDrive;
            servo.yDriveBase = oldYDrive;
            servo.zDriveBase = oldZDrive;
        }
    }

    internal class ModifiedJoint
    {
        public ConfigurableJoint joint;
        public JointDrive oldAXDrive;
        public JointDrive oldAYZDrive;
        public JointDrive oldXDrive;
        public JointDrive oldYDrive;
        public JointDrive oldZDrive;

        public ModifiedJoint(ConfigurableJoint target)
        {
            joint = target;
            oldAXDrive = target.angularXDrive;
            oldAYZDrive = target.angularYZDrive;
            oldXDrive = target.xDrive;
            oldYDrive = target.yDrive;
            oldZDrive = target.zDrive;
        }

        public void Reset()
        {
            joint.angularXDrive = oldAXDrive;
            joint.angularYZDrive = oldAYZDrive;
            joint.xDrive = oldXDrive;
            joint.yDrive = oldYDrive;
            joint.zDrive = oldZDrive;
        }
    }
}
