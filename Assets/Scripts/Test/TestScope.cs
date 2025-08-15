using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Utils;

namespace Test
{
    //打开Scene —— TestScope
    public class TestScope : MonoBehaviour
    {
        private Scope _scope;
        private Image _bg;

        void Start()
        {
            _scope = new Scope("TestScope");
            _bg = transform.Find("bg").GetComponent<Image>();
            _scope.RootGameObject = gameObject;
            _scope.StartCoroutine(ChangeBg());
        }

        private async void LoadBg(int index)
        {
            var img = await _scope.LoadAssetAsync<Sprite>($"Assets/Res/ImageSprite/bg{index}.png");
            _bg.sprite = img;
        }

        private IEnumerator ChangeBg()
        {
            int index = 1;
            while (index <= 3)
            {
                LoadBg(index);
                yield return new WaitForSeconds(10f);
                index++;
            }
        }
    }
}