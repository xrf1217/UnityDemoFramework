using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Utils;

namespace Test
{
    
   
    //打开Scene —— TestEventManager
    public class TestEventManager: MonoBehaviour
    {
        public static EventDesc<int> ClickChangeCount = new EventDesc<int>(nameof(ClickChangeCount));
        public static EventDesc<int> TestIsSticky = new EventDesc<int>(nameof(TestIsSticky),true);
        
        private Button _button;
        private int _count = 0;
        private void Start()
        {
            _button = transform.Find("bg/Button/").GetComponent<Button>();
            _button.onClick.AddListener(OnClickButton);
            TestIsSticky.Broadcast(10);
        }   
        private void OnClickButton()
        {
            _count++;
            ClickChangeCount.Broadcast(_count);
        }

        private void OnTestIsSticky(EventDesc eventdesc, object[] data)
        {
            var count = TestIsSticky.GetArgs1(data);
            ClickChangeCount.Broadcast(count);
        }
    }
}