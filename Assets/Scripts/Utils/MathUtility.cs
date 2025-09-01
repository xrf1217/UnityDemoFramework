using System;
using UnityEngine;
using UnityEngine.Events;

namespace Utils
{
    public class MathUtility
    {
        #region 角度和弧度

        /// <summary>
        /// 角度转弧度
        /// </summary>
        /// <param name="degree">角度值</param>
        /// <returns>弧度值</returns>
        public static float Deg2Rad(float degree)
        {
            return degree * Mathf.Deg2Rad;
        }

        /// <summary>
        /// 弧度转角度
        /// </summary>
        /// <param name="radian">弧度值</param>
        /// <returns>角度值</returns>
        public static float Rad2Deg(float radian)
        {
            return radian * Mathf.Rad2Deg;
        }

        #endregion

        #region 距离

        /// <summary>
        /// XZ平面上两点之间的距离
        /// </summary>
        /// <param name="srcPos"></param>
        /// <param name="targetPos"></param>
        /// <returns></returns>
        public static float GetObjDistanceXZ(Vector3 srcPos, Vector3 targetPos)
        {
            srcPos.y = 0;
            targetPos.y = 0;
            return Vector3.Distance(srcPos, targetPos);
        }

        /// <summary>
        /// XY平面上两点之间的距离
        /// </summary>
        /// <param name="srcPos"></param>
        /// <param name="targetPos"></param>
        /// <returns></returns>
        public static float GetObjDistanceXY(Vector3 srcPos, Vector3 targetPos)
        {
            srcPos.z = 0;
            targetPos.z = 0;
            return Vector3.Distance(srcPos, targetPos);
        }

        /// <summary>
        /// 判断XZ平面两点之间距离是否小于等于目标距离
        /// </summary>
        /// <param name="srcPos"></param>
        /// <param name="targetPos"></param>
        /// <param name="dis">距离</param>
        /// <returns></returns>
        public static bool CheckObjDistanceXZ(Vector3 srcPos, Vector3 targetPos, float dis)
        {
            return GetObjDistanceXZ(srcPos, targetPos) <= dis;
        }

        /// <summary>
        /// 判断XY平面两点之间距离是否小于等于目标距离
        /// </summary>
        /// <param name="srcPos"></param>
        /// <param name="targetPos"></param>
        /// <param name="dis">距离</param>
        public static bool CheckObjDistanceXY(Vector3 srcPos, Vector3 targetPos, float dis)
        {
            return GetObjDistanceXY(srcPos, targetPos) <= dis;
        }

        #endregion

        #region 位置

        /// <summary>
        /// 某个世界坐标点是否在屏幕可见范围外
        /// </summary>
        /// <param name="pos">世界坐标点</param>
        /// <returns>true：在屏幕范围外 false：在屏幕范围内</returns>
        public static bool IsWorldPosOutScreen(Vector3 pos)
        {
            Vector3 screenPos = Camera.main.WorldToScreenPoint(pos);
            // 是否在屏幕范围内
            if (0 <= screenPos.x && screenPos.x <= Screen.width &&
                0 <= screenPos.y && screenPos.y <= Screen.height)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// 判断目标点是否在指定扇形范围内
        /// </summary>
        /// <param name="pos">扇形中线点坐标</param>
        /// <param name="forward">自己朝向</param>
        /// <param name="targetPos">目标坐标点</param>
        /// <param name="radius">扇形半径</param>
        /// <param name="angle">扇形角度</param>
        /// <returns></returns>
        public static bool IsInSectorRangeXZ(Vector3 pos, Vector3 forward, Vector3 targetPos, float radius, float angle)
        {
            pos.y = 0;
            forward.y = 0;
            targetPos.y = 0;

            // 距离不超过扇形半径 && 夹角在扇形范围内
            return CheckObjDistanceXZ(pos, targetPos, radius) && Vector3.Angle(forward, targetPos - pos) <= angle / 2f;
        }

        #endregion

        #region 射线检测

        /// <summary>
        /// 射线检测获取一个对象
        /// </summary>
        /// <param name="ray">射线</param>
        /// <param name="callback">回调函数（将RaycastHit信息传递出去）</param>
        /// <param name="maxDistance">射线最大距离</param>
        /// <param name="layerMask">层级</param>
        public static void RayCast(Ray ray, UnityAction<RaycastHit> callback, float maxDistance, int layerMask)
        {
            if (Physics.Raycast(ray, out RaycastHit hitInfo, maxDistance, layerMask))
            {
                callback?.Invoke(hitInfo);
            }
        }

        /// <summary>
        /// 射线检测获取一个对象
        /// </summary>
        /// <param name="ray">射线</param>
        /// <param name="callback">回调函数（将GameObject信息传递出去）</param>
        /// <param name="maxDistance">射线最大距离</param>
        /// <param name="layerMask">层级</param>
        public static void RayCast(Ray ray, UnityAction<GameObject> callback, float maxDistance, int layerMask)
        {
            if (Physics.Raycast(ray, out RaycastHit hitInfo, maxDistance, layerMask))
            {
                callback?.Invoke(hitInfo.collider.gameObject);
            }
        }

        /// <summary>
        /// 射线检测获取一个脚本
        /// </summary>
        /// <param name="ray">射线</param>
        /// <param name="callback">回调函数（将对象脚本传递出去）</param>
        /// <param name="maxDistance">射线最大距离</param>
        /// <param name="layerMask">层级</param>
        public static void RayCast<T>(Ray ray, UnityAction<T> callback, float maxDistance, int layerMask)
        {
            if (Physics.Raycast(ray, out RaycastHit hitInfo, maxDistance, layerMask))
            {
                callback?.Invoke(hitInfo.collider.gameObject.GetComponent<T>());
            }
        }

        /// <summary>
        /// 射线检测获取所有对象
        /// </summary>
        /// <param name="ray">射线</param>
        /// <param name="callback">回调函数（将RaycastHit信息传递出去）</param>
        /// <param name="maxDistance">射线最大距离</param>
        /// <param name="layerMask">层级</param>
        public static void RayCastAll(Ray ray, UnityAction<RaycastHit> callback, float maxDistance, int layerMask)
        {
            RaycastHit[] hitInfos = Physics.RaycastAll(ray, maxDistance, layerMask);
            for (int i = 0; i < hitInfos.Length; i++)
            {
                callback?.Invoke(hitInfos[i]);
            }
        }

        /// <summary>
        /// 射线检测获取所有对象
        /// </summary>
        /// <param name="ray">射线</param>
        /// <param name="callback">回调函数（将GameObject信息传递出去）</param>
        /// <param name="maxDistance">射线最大距离</param>
        /// <param name="layerMask">层级</param>
        public static void RayCastAll(Ray ray, UnityAction<GameObject> callback, float maxDistance, int layerMask)
        {
            RaycastHit[] hitInfos = Physics.RaycastAll(ray, maxDistance, layerMask);
            for (int i = 0; i < hitInfos.Length; i++)
            {
                callback?.Invoke(hitInfos[i].collider.gameObject);
            }
        }

        /// <summary>
        /// 射线检测获取所有脚本
        /// </summary>
        /// <param name="ray">射线</param>
        /// <param name="callback">回调函数（将对象脚本传递出去）</param>
        /// <param name="maxDistance">射线最大距离</param>
        /// <param name="layerMask">层级</param>
        public static void RayCastAll<T>(Ray ray, UnityAction<T> callback, float maxDistance, int layerMask)
        {
            RaycastHit[] hitInfos = Physics.RaycastAll(ray, maxDistance, layerMask);
            for (int i = 0; i < hitInfos.Length; i++)
            {
                callback?.Invoke(hitInfos[i].collider.gameObject.GetComponent<T>());
            }
        }

        #endregion

        #region 范围检测

        /// <summary>
        /// 盒状范围检测
        /// </summary>
        /// <param name="center">中心点</param>
        /// <param name="rotation">旋转角度</param>
        /// <param name="haltExtents">长宽高的一半</param>
        /// <param name="layerMask">层级</param>
        /// <param name="callback">回调函数</param>
        /// <typeparam name="T">想要获取的信息类型（GameObject、Collider、对象脚本类型）</typeparam>
        public static void OverlapBox<T>(Vector3 center, Quaternion rotation, Vector3 haltExtents, int layerMask,
            UnityAction<T> callback) where T : class
        {
            Type type = typeof(T);
            Collider[] colliders =
                Physics.OverlapBox(center, haltExtents, rotation, layerMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (type == typeof(Collider))
                {
                    callback?.Invoke(colliders[i] as T);
                }
                else if (type == typeof(GameObject))
                {
                    callback?.Invoke(colliders[i].gameObject as T);
                }
                else
                {
                    callback?.Invoke(colliders[i].gameObject.GetComponent<T>());
                }
            }
        }

        /// <summary>
        /// 球状范围检测
        /// </summary>
        /// <param name="center">中心点</param>
        /// <param name="radius">球体半径</param>
        /// <param name="layerMask">层级</param>
        /// <param name="callback">回调函数</param>
        /// <typeparam name="T">想要获取的信息类型（GameObject、Collider、对象脚本类型）</typeparam>
        public static void OverlapSphere<T>(Vector3 center, float radius, int layerMask, UnityAction<T> callback)
            where T : class
        {
            Type type = typeof(T);
            Collider[] colliders =
                Physics.OverlapSphere(center, radius, layerMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (type == typeof(Collider))
                {
                    callback?.Invoke(colliders[i] as T);
                }
                else if (type == typeof(GameObject))
                {
                    callback?.Invoke(colliders[i].gameObject as T);
                }
                else
                {
                    callback?.Invoke(colliders[i].gameObject.GetComponent<T>());
                }
            }
        }
        #endregion
    }
}