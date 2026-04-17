using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace CLRI.Helpers
{
    public static class TextObjectExtensions
    {
        public static TextObject Join(this TextObject obj1, string seperator, params TextObject[] objs)
        {
            string _orig = obj1.ToString();
            string[] _params = objs.Select(o => o.ToString()).ToArray();
            return new TextObject(_orig + seperator + string.Join(seperator, _params));
        }
        public static TextObject Join(this TextObject obj1, params TextObject[] objs) => Join(obj1, " ", objs);
    }
}
