using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UI.ScrollView;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

class Item
{
    public Transform Transform;
    public Text Name;
    public Image Icon;
}
public class TestScrollView : MonoBehaviour
{
    private ScrollView _scrollView;
    private ScrollViewAdapter<Item> _scrollViewAdapter;
    
    void Start()
    {
        _scrollView = transform.Find("Scroll View").GetComponent<ScrollView>();
        _scrollViewAdapter = new ScrollViewAdapter<Item>(_scrollView, BindItemView, CreateItemView, SetSize);
        _scrollViewAdapter.SetCount(100);
       
    }
    
    // Update is called once per frame
    void Update()
    {
        
    }

    void BindItemView(int i, Item item)
    {
        int index = 5 * i;
        item.Name.text = index.ToString();
        item.Icon.color = new Color((float)(index % 256)/256, (float)(256-(index % 256))/256 , (float)(index % 256),256);
    }

    Item CreateItemView(Transform transform)
    {
        Item item = new Item();
        item.Transform = transform;
        item.Name = transform.Find("name").GetComponent<Text>();
        item.Icon = transform.Find("icon").GetComponent<Image>();
        return item;
    }

    Vector2 SetSize(int index)
    {
        Debug.Log(index);
        return new Vector2(300, index * 20);
    }

    [Button]
    void SetIndex(int index)
    {
        _scrollView.UpdateData(true,index);
    }
    
}
