using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Utils;

namespace Test
{
    
    //打开Scene —— TestScope
    public class ChangeClickCount : MonoBehaviour
    {

        private Text _text;
     
        void Start()
        {
            _text = GetComponent<Text>();
            TestEventManager.ClickChangeCount.Register(OnClickChangeCount);
        }

        private void OnClickChangeCount(EventDesc eventdesc, object[] data)
        {
            var count = TestEventManager.ClickChangeCount.GetArgs1(data);
            _text.text = $"点击的次数{count}";
        }
    }
}