using System.Collections;
using System.Collections.Generic;
using System.IO.Ports;
using Unity.VisualScripting;
using UnityEngine;
using static IMUInterpreter;
using static TMPro.SpriteAssetUtilities.TexturePacker_JsonArray;

public class IMUInterpreter : MonoBehaviour
{
    public enum AxisOrder
    { 
        XYZ,
        XZY,
        YXZ,
        YZX,
        ZXY,
        ZYX
    }

    private SerialPort sp = new("COM5", 115200);

    public float beta = 0.1f;
    public AxisOrder axisOrder = 0;
    public Quaternion IMU = new();

    private float lastTime;

    void Madgwick(float inGX, float inGY, float inGZ, float inAX, float inAY, float inAZ, float inMX, float inMY, float inMZ)
    {
        float gx = inGX;
        float gy = inGY;
        float gz = inGZ;
        float ax = inAX;
        float ay = inAY;
        float az = inAZ;
        float mx = inMX;
        float my = inMY;
        float mz = inMZ;

        switch ((int)axisOrder)
        {
            case 0:
                mx = inMX;
                my = inMY;
                mz = inMZ;
                break;
            case 1:
                mx = inMX;
                my = inMZ;
                mz = inMY;
                break;
            case 2:
                mx = inMY;
                my = inMX;
                mz = inMZ;
                break;
            case 3:
                mx = inMY;
                my = inMZ;
                mz = inMX;
                break;
            case 4:
                mx = inMZ;
                my = inMX;
                mz = inMY;
                break;
            case 5:
                mx = inMZ;
                my = inMY;
                mz = inMX;
                break;
        }

        float q0 = IMU.y;
        float q1 = IMU.x;
        float q2 = IMU.z;
        float q3 = IMU.w;

        float recipNorm;
        float s0, s1, s2, s3;
        float qDot1, qDot2, qDot3, qDot4;
        float hx, hy;
        float _2q0mx, _2q0my, _2q0mz, _2q1mx, _2bx, _2bz, _4bx, _4bz, _2q0, _2q1, _2q2, _2q3, _2q0q2, _2q2q3, q0q0, q0q1, q0q2, q0q3, q1q1, q1q2, q1q3, q2q2, q2q3, q3q3;

        // Convert gyroscope degrees/sec to radians/sec
        gx *= (float)0.0174533f;
        gy *= (float)0.0174533f;
        gz *= (float)0.0174533f;

        // Rate of change of quaternion from gyroscope
        qDot1 = (float)0.5f * (-q1 * gx - q2 * gy - q3 * gz);
        qDot2 = (float)0.5f * (q0 * gx + q2 * gz - q3 * gy);
        qDot3 = (float)0.5f * (q0 * gy - q1 * gz + q3 * gx);
        qDot4 = (float)0.5f * (q0 * gz + q1 * gy - q2 * gx);

        // Compute feedback only if accelerometer measurement valid (avoids NaN in accelerometer normalisation)
        if (!((ax == (float)0.0f) && (ay == (float)0.0f) && (az == (float)0.0f)))
        {

            // Normalise accelerometer measurement
            recipNorm = 1 / Mathf.Sqrt(ax * ax + ay * ay + az * az);
            ax *= recipNorm;
            ay *= recipNorm;
            az *= recipNorm;

            // Normalise magnetometer measurement
            recipNorm = 1 / Mathf.Sqrt(mx * mx + my * my + mz * mz);
            mx *= recipNorm;
            my *= recipNorm;
            mz *= recipNorm;

            // Auxiliary variables to avoid repeated arithmetic
            _2q0mx = (float)2.0f * q0 * mx;
            _2q0my = (float)2.0f * q0 * my;
            _2q0mz = (float)2.0f * q0 * mz;
            _2q1mx = (float)2.0f * q1 * mx;
            _2q0 = (float)2.0f * q0;
            _2q1 = (float)2.0f * q1;
            _2q2 = (float)2.0f * q2;
            _2q3 = (float)2.0f * q3;
            _2q0q2 = (float)2.0f * q0 * q2;
            _2q2q3 = (float)2.0f * q2 * q3;
            q0q0 = q0 * q0;
            q0q1 = q0 * q1;
            q0q2 = q0 * q2;
            q0q3 = q0 * q3;
            q1q1 = q1 * q1;
            q1q2 = q1 * q2;
            q1q3 = q1 * q3;
            q2q2 = q2 * q2;
            q2q3 = q2 * q3;
            q3q3 = q3 * q3;

            // Reference direction of Earth's magnetic field
            hx = mx * q0q0 - _2q0my * q3 + _2q0mz * q2 + mx * q1q1 + _2q1 * my * q2 + _2q1 * mz * q3 - mx * q2q2 - mx * q3q3;
            hy = _2q0mx * q3 + my * q0q0 - _2q0mz * q1 + _2q1mx * q2 - my * q1q1 + my * q2q2 + _2q2 * mz * q3 - my * q3q3;
            _2bx = Mathf.Sqrt(hx * hx + hy * hy);
            _2bz = -_2q0mx * q2 + _2q0my * q1 + mz * q0q0 + _2q1mx * q3 - mz * q1q1 + _2q2 * my * q3 - mz * q2q2 + mz * q3q3;
            _4bx = (float)2.0f * _2bx;
            _4bz = (float)2.0f * _2bz;

            // Gradient decent algorithm corrective step
            s0 = -_2q2 * ((float)2.0f * q1q3 - _2q0q2 - ax) + _2q1 * ((float)2.0f * q0q1 + _2q2q3 - ay) - _2bz * q2 * (_2bx * ((float)0.5f - q2q2 - q3q3) + _2bz * (q1q3 - q0q2) - mx) + (-_2bx * q3 + _2bz * q1) * (_2bx * (q1q2 - q0q3) + _2bz * (q0q1 + q2q3) - my) + _2bx * q2 * (_2bx * (q0q2 + q1q3) + _2bz * ((float)0.5f - q1q1 - q2q2) - mz);
            s1 = _2q3 * ((float)2.0f * q1q3 - _2q0q2 - ax) + _2q0 * ((float)2.0f * q0q1 + _2q2q3 - ay) - (float)4.0f * q1 * (1 - (float)2.0f * q1q1 - (float)2.0f * q2q2 - az) + _2bz * q3 * (_2bx * ((float)0.5f - q2q2 - q3q3) + _2bz * (q1q3 - q0q2) - mx) + (_2bx * q2 + _2bz * q0) * (_2bx * (q1q2 - q0q3) + _2bz * (q0q1 + q2q3) - my) + (_2bx * q3 - _4bz * q1) * (_2bx * (q0q2 + q1q3) + _2bz * ((float)0.5f - q1q1 - q2q2) - mz);
            s2 = -_2q0 * ((float)2.0f * q1q3 - _2q0q2 - ax) + _2q3 * ((float)2.0f * q0q1 + _2q2q3 - ay) - (float)4.0f * q2 * (1 - (float)2.0f * q1q1 - (float)2.0f * q2q2 - az) + (-_4bx * q2 - _2bz * q0) * (_2bx * ((float)0.5f - q2q2 - q3q3) + _2bz * (q1q3 - q0q2) - mx) + (_2bx * q1 + _2bz * q3) * (_2bx * (q1q2 - q0q3) + _2bz * (q0q1 + q2q3) - my) + (_2bx * q0 - _4bz * q2) * (_2bx * (q0q2 + q1q3) + _2bz * ((float)0.5f - q1q1 - q2q2) - mz);
            s3 = _2q1 * ((float)2.0f * q1q3 - _2q0q2 - ax) + _2q2 * ((float)2.0f * q0q1 + _2q2q3 - ay) + (-_4bx * q3 + _2bz * q1) * (_2bx * ((float)0.5f - q2q2 - q3q3) + _2bz * (q1q3 - q0q2) - mx) + (-_2bx * q0 + _2bz * q2) * (_2bx * (q1q2 - q0q3) + _2bz * (q0q1 + q2q3) - my) + _2bx * q1 * (_2bx * (q0q2 + q1q3) + _2bz * ((float)0.5f - q1q1 - q2q2) - mz);
            recipNorm = 1 / Mathf.Sqrt(s0 * s0 + s1 * s1 + s2 * s2 + s3 * s3); // normalise step magnitude
            s0 *= recipNorm;
            s1 *= recipNorm;
            s2 *= recipNorm;
            s3 *= recipNorm;

            // Apply feedback step
            qDot1 -= beta * s0;
            qDot2 -= beta * s1;
            qDot3 -= beta * s2;
            qDot4 -= beta * s3;
        }

        // Integrate rate of change of quaternion to yield quaternion
        float deltaT = Time.time - lastTime;

        q0 += qDot1 * deltaT;
        q1 += qDot2 * deltaT;
        q2 += qDot3 * deltaT;
        q3 += qDot4 * deltaT;

        // Normalise quaternion
        recipNorm = 1 / Mathf.Sqrt(q0 * q0 + q1 * q1 + q2 * q2 + q3 * q3);
        q0 *= recipNorm;
        q1 *= recipNorm;
        q2 *= recipNorm;
        q3 *= recipNorm;

        IMU = new Quaternion(q1, q0, q2, q3);

        lastTime = Time.time;
    }

    void OnEnable()
    {
        sp.Open();

        IMU = transform.rotation;
    }

    void Update()
    {
        if (sp.IsOpen)
        {
            while (sp.BytesToRead > 0)
            {
                // MagX, MagY, MagZ, GyrX, GyrY, GyrZ, AccX, AccY, AccZ
                string[] data = sp.ReadLine().Split(",");

                Madgwick(
                    float.Parse(data[3]), 
                    float.Parse(data[4]), 
                    float.Parse(data[5]), 
                    float.Parse(data[6]), 
                    float.Parse(data[7]), 
                    float.Parse(data[8]),
                    float.Parse(data[0]),
                    float.Parse(data[1]),
                    float.Parse(data[2])
                );

                transform.rotation = IMU;
            }
        }
    }

    private void OnApplicationQuit()
    {
        sp.Close();
    }
}
