using UnityEngine;
using BeltainsTools.Maths;
using System.Collections.Generic;

namespace BeltainsTools.Juice
{
    public static class DampedSpring
    {
        /// <summary>How a spring moves. Serializable, so a set of settings can be authored and applied to a spring at runtime</summary>
        [System.Serializable]
        public struct Settings
        {
            [Tooltip("How quickly the spring closes in on its target. Higher is snappier")]
            public float Frequency;
            [Range(0f, 1f), Tooltip("1 settles without overshooting, lower values bounce more")]
            public float Damping01;

            public Settings(float frequency, float damping01)
            {
                Frequency = frequency;
                Damping01 = damping01;
            }
        }


        [System.Serializable]
        public abstract class Base
        {
            [SerializeField]
            protected float m_Frequency;
            [SerializeField, Range(0f, 1f)]
            protected float m_Damping01;

            private float m_Epsilon;

            /// <summary>The spring's frequency and damping. Can be changed mid-motion, the spring carries on from where it is</summary>
            public Settings Settings
            {
                get => new Settings(m_Frequency, m_Damping01);
                set
                {
                    m_Frequency = value.Frequency;
                    m_Damping01 = Mathf.Clamp01(value.Damping01);
                }
            }

            public Base(float frequency, float damping01, float epsilon = 0.0001f)
            {
                m_Frequency = frequency;
                m_Damping01 = damping01;
                m_Epsilon = epsilon;
            }

            /// <summary>Update by standard <see cref="Time.deltaTime"/> step</summary>
            public void Update() => Update(Time.deltaTime);
            /// <summary>Update by standard <see cref="Time.fixedDeltaTime"/> step</summary>
            public void FixedUpdate() => Update(Time.fixedDeltaTime);
            public void Update(float deltaTime)
            {
                if (m_Epsilon > 0f && GetIsResting(m_Epsilon))
                {
                    Settle();
                    return;
                }
                OnUpdate(deltaTime);
            }

            /// <summary>Whether it's close enough to its target, and slow enough to stay there, to stop updating</summary>
            /// <remarks>NB: a speed of epsilon x frequency is about what it takes to get epsilon away from the target</remarks>
            protected abstract bool GetIsResting(float epsilon);
            /// <summary>Stop dead on the target</summary>
            protected abstract void Settle();
            protected abstract void OnUpdate(float deltaTime);
        }

        [System.Serializable]
        public abstract class Base<T> : Base where T : struct, System.IEquatable<T>
        {
            private T m_TargetValue;

            private T m_CurrentValue;
            private T m_CurrentVelocity;

            public delegate void ValueChangedDelegate(T newValue);
            [System.NonSerialized]
            public HashSet<ValueChangedDelegate> m_ValueChangedListeners = new HashSet<ValueChangedDelegate>();

            public T Current => m_CurrentValue;
            public T Target => m_TargetValue;
            /// <summary>How fast <see cref="Current"/> is changing, per second</summary>
            public T Velocity => m_CurrentVelocity;
            /// <summary>Whether it's stopped exactly on its target. Springs with an epsilon of 0 may never quite get there</summary>
            public bool IsSettled => m_CurrentValue.Equals(m_TargetValue) && m_CurrentVelocity.Equals(default(T));

            [System.Obsolete("Please use Current instead!")]
            public T Value => m_CurrentValue;



            public static implicit operator T(Base<T> dampedSpring)
            {
                return dampedSpring.m_CurrentValue;
            }

            public Base(float frequency, float damping01, float epsilon = 0.0001f)
                : base(frequency, damping01, epsilon) { }
            public Base(float frequency, float damping01, T targetValue, T startValue, float epsilon = 0.0001f)
                : base (frequency, damping01, epsilon)
            {
                Set(targetValue, startValue);
            }

            /// <inheritdoc cref="Init(T, T, ValueChangedDelegate)"/>
            public void Init(T value, ValueChangedDelegate onValueChanged = null)
            {
                Stop();
                Init(value, value, onValueChanged);
            }
            /// <summary>
            /// Initialise this <see cref="DampedSpring"/> with starting values and an optional callback.
            /// <para>Please ensure <see cref="DeInit"/> is called before trying to initialise again.</para>
            /// </summary>
            public void Init(T targetValue, T currentValue, ValueChangedDelegate onValueChanged = null)
            {
                if (onValueChanged != null)
                    AddListener(onValueChanged);
                Set(targetValue, currentValue);
            }

            public void DeInit()
            {
                m_ValueChangedListeners.Clear();
            }

            public void AddListener(ValueChangedDelegate callback)
            {
                m_ValueChangedListeners.Add(callback);
            }

            public void RemoveListener(ValueChangedDelegate callback)
            {
                m_ValueChangedListeners.Remove(callback);
            }

            /// <summary>Move to <paramref name="value"/> instantly and stay there, dropping any velocity</summary>
            public void Set(T value)
            {
                Stop();
                Set(value, value);
            }
            /// <summary>Set the <see cref="Current"/> and <see cref="Target"/> values instantly, forcing a 0s update. Keeps its velocity, see <see cref="Stop"/></summary>
            public void Set(T target, T current)
            {
                SetTarget_internal(target);
                SetCurrent_internal(current, forceSet: true);
                Update(0);
            }

            public void SetCurrent(T currentValue) => SetCurrent_internal(currentValue, forceSet: false);
            private void SetCurrent_internal(T currentValue, bool forceSet)
            {
                if (!forceSet && m_CurrentValue.Equals(currentValue))
                    return;

                m_CurrentValue = currentValue;

                foreach (ValueChangedDelegate listener in m_ValueChangedListeners)
                    listener.Invoke(m_CurrentValue);
            }

            /// <summary>Set how fast it's moving, eg. to knock it away from its target</summary>
            public void SetVelocity(T velocity) => m_CurrentVelocity = velocity;
            /// <summary>Drop any velocity. It still heads for its target if it isn't there yet</summary>
            public void Stop() => m_CurrentVelocity = default;

            public void SetTarget(T targetRestValue) => SetTarget_internal(targetRestValue);
            private void SetTarget_internal(T targetRestValue)
            {
                m_TargetValue = targetRestValue;
            }


            protected override void Settle()
            {
                Stop();
                SetCurrent_internal(m_TargetValue, forceSet: false);
            }

            protected abstract void OnUpdate(float deltaTime, ref T currentValue, ref T currentVelocity, T targetValue);
            protected override void OnUpdate(float deltaTime)
            {
                T current = m_CurrentValue;
                OnUpdate(deltaTime, ref current, ref m_CurrentVelocity, m_TargetValue);
                SetCurrent_internal(current, forceSet: false); // funnelling the updated current value through the setter to ensure any effects are applied
            }
        }



        [System.Serializable]
        public class Float : Base<float>
        {
            public Float(float frequency, float damping01, float epsilon = 0.0001f)
                : base(frequency, damping01, epsilon) { }
            public Float(float frequency, float damping01, float restValue, float startValue, float epsilon = 0.0001f)
                : base(frequency, damping01, restValue, startValue, epsilon) { }


            /// <summary>Knock it, on top of however fast it's already moving</summary>
            public void AddVelocity(float velocity) => SetVelocity(Velocity + velocity);

            protected override bool GetIsResting(float epsilon)
            {
                return Current.Approximately(Target, epsilon) && Mathf.Abs(Velocity) <= epsilon * m_Frequency;
            }

            protected override void OnUpdate(
                float deltaTime, 
                ref float currentValue, 
                ref float currentVelocity, 
                float targetValue
                )
            {
                DampedSpringMotion.CalcDampedSimpleHarmonicMotion(ref currentValue, ref currentVelocity, targetValue, deltaTime, m_Frequency, m_Damping01);
            }
        }

        [System.Serializable]
        public class Vector2 : Base<UnityEngine.Vector2>
        {
            public Vector2(float frequency, float damping01, float epsilon = 0.0001f)
                : base(frequency, damping01, epsilon) { }
            public Vector2(float frequency, float damping01, UnityEngine.Vector2 restValue, UnityEngine.Vector2 startValue, float epsilon = 0.0001f)
                : base(frequency, damping01, restValue, startValue, epsilon) { }


            /// <summary>Knock it, on top of however fast it's already moving</summary>
            public void AddVelocity(UnityEngine.Vector2 velocity) => SetVelocity(Velocity + velocity);

            protected override bool GetIsResting(float epsilon)
            {
                float maxSpeed = epsilon * m_Frequency;
                return UnityEngine.Vector2.SqrMagnitude(Current - Target) < epsilon * epsilon && UnityEngine.Vector2.SqrMagnitude(Velocity) <= maxSpeed * maxSpeed;
            }

            protected override void OnUpdate(
                float deltaTime, 
                ref UnityEngine.Vector2 currentValue, 
                ref UnityEngine.Vector2 currentVelocity, 
                UnityEngine.Vector2 targetValue
                )
            {
                DampedSpringMotion.CalcDampedSimpleHarmonicMotion(ref currentValue, ref currentVelocity, targetValue, deltaTime, m_Frequency, m_Damping01);
            }
        }

        [System.Serializable]
        public class Vector3 : Base<UnityEngine.Vector3>
        {
            public Vector3(float frequency, float damping01, float epsilon = 0.0001f)
                : base(frequency, damping01, epsilon) { }
            public Vector3(float frequency, float damping01, UnityEngine.Vector3 restValue, UnityEngine.Vector3 startValue, float epsilon = 0.0001f)
                : base(frequency, damping01, restValue, startValue, epsilon) { }


            /// <summary>Knock it, on top of however fast it's already moving</summary>
            public void AddVelocity(UnityEngine.Vector3 velocity) => SetVelocity(Velocity + velocity);

            protected override bool GetIsResting(float epsilon)
            {
                float maxSpeed = epsilon * m_Frequency;
                return UnityEngine.Vector3.SqrMagnitude(Current - Target) < epsilon * epsilon && UnityEngine.Vector3.SqrMagnitude(Velocity) <= maxSpeed * maxSpeed;
            }

            protected override void OnUpdate(
                float deltaTime, 
                ref UnityEngine.Vector3 currentValue, 
                ref UnityEngine.Vector3 currentVelocity, 
                UnityEngine.Vector3 targetValue
                )
            {
                DampedSpringMotion.CalcDampedSimpleHarmonicMotion(ref currentValue, ref currentVelocity, targetValue, deltaTime, m_Frequency, m_Damping01);
            }
        }

        [System.Serializable]
        public class Vector4 : Base<UnityEngine.Vector4>
        {
            public Vector4(float frequency, float damping01, float epsilon = 0.0001f)
                : base(frequency, damping01, epsilon) { }
            public Vector4(float frequency, float damping01, UnityEngine.Vector4 restValue, UnityEngine.Vector4 startValue, float epsilon = 0.0001f)
                : base(frequency, damping01, restValue, startValue, epsilon) { }


            /// <summary>Knock it, on top of however fast it's already moving</summary>
            public void AddVelocity(UnityEngine.Vector4 velocity) => SetVelocity(Velocity + velocity);

            protected override bool GetIsResting(float epsilon)
            {
                float maxSpeed = epsilon * m_Frequency;
                return UnityEngine.Vector4.SqrMagnitude(Current - Target) < epsilon * epsilon && UnityEngine.Vector4.SqrMagnitude(Velocity) <= maxSpeed * maxSpeed;
            }

            protected override void OnUpdate(
                float deltaTime, 
                ref UnityEngine.Vector4 currentValue, 
                ref UnityEngine.Vector4 currentVelocity, 
                UnityEngine.Vector4 targetValue
                )
            {
                DampedSpringMotion.CalcDampedSimpleHarmonicMotion(ref currentValue, ref currentVelocity, targetValue, deltaTime, m_Frequency, m_Damping01);
            }
        }

        [System.Serializable]
        public class Quaternion : Base<UnityEngine.Quaternion>
        {
            public Quaternion(float frequency, float damping01, float epsilon = 0.0001f)
                : base(frequency, damping01, epsilon) { }
            public Quaternion(float frequency, float damping01, UnityEngine.Quaternion restValue, UnityEngine.Quaternion startValue, float epsilon = 0.0001f)
                : base(frequency, damping01, restValue, startValue, epsilon) { }

            protected override bool GetIsResting(float epsilon)
            {
                // NB: by component like it's sprung, comparing directions would miss any roll. Negated is the same rotation
                float maxSpeed = epsilon * m_Frequency;
                float sign = UnityEngine.Quaternion.Dot(Current, Target) < 0f ? -1f : 1f;
                return GetSqrDistance(Current, Target, sign) < epsilon * epsilon && GetSqrDistance(Velocity, default, 1f) <= maxSpeed * maxSpeed;
            }

            private static float GetSqrDistance(UnityEngine.Quaternion a, UnityEngine.Quaternion b, float sign)
            {
                UnityEngine.Vector4 difference = new UnityEngine.Vector4(a.x - b.x * sign, a.y - b.y * sign, a.z - b.z * sign, a.w - b.w * sign);
                return difference.sqrMagnitude;
            }

            protected override void OnUpdate(
                float deltaTime, 
                ref UnityEngine.Quaternion currentValue, 
                ref UnityEngine.Quaternion currentVelocity, 
                UnityEngine.Quaternion targetValue
                )
            {
                DampedSpringMotion.CalcDampedSimpleHarmonicMotion(ref currentValue, ref currentVelocity, targetValue, deltaTime, m_Frequency, m_Damping01);
            }
        }
    }
}
