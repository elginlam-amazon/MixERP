/********************************************************************************
Copyright (C) Binod Nepal, Mix Open Foundation (http://mixof.org).

This file is part of MixERP.

MixERP is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

MixERP is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with MixERP.  If not, see <http://www.gnu.org/licenses/>.
***********************************************************************************/

using MixERP.Net.Common.Helpers;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudItemSelector
    {
        /// <summary>
        ///     Registers the ScrudItemSelector.js reference (formerly an assembly script resource). The embedded resource is
        ///     served at /_mixerp/scripts/MixERP.Net.WebControls.ScrudFactory/MixERP.Net.WebControls.ScrudFactory.ScrudItemSelector.js.
        /// </summary>
        private void AddJavascript()
        {
            JSUtility.AddJSReference(this.Registry, "MixERP.Net.WebControls.ScrudFactory.ScrudItemSelector.js", "ScrudItemSelector", typeof(ScrudItemSelector));
        }
    }
}
