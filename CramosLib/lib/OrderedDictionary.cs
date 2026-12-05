using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public class OrderedDictionary<TKey, TValue>
    {
        private readonly Dictionary<TKey, TValue> _dict = new Dictionary<TKey, TValue>();
        private readonly List<TKey> _keys = new List<TKey>();

        public void Add(TKey key, TValue value)
        {
            if (!_dict.ContainsKey(key))
            {
                _keys.Add(key);
                _dict[key] = value;
            }
            else
            {
                throw new ArgumentException("Key already exists.");
            }
        }

        public TValue Get(TKey key) => _dict[key];

        public bool ContainsKey(TKey key) => _dict.ContainsKey(key);

        public void Remove(TKey key)
        {
            if (_dict.ContainsKey(key))
            {
                _dict.Remove(key);
                _keys.Remove(key);
            }
        }

        public int Count() => this._keys.Count;
        public void Update(TKey key, TValue newValue)
        {
            if (_dict.ContainsKey(key))
            {
                _dict[key] = newValue;
            }
        }

        public IEnumerable<KeyValuePair<TKey, TValue>> GetOrderedItems()
        {
            foreach (var key in _keys)
            {
                yield return new KeyValuePair<TKey, TValue>(key, _dict[key]);
            }
        }
 
    }

}
