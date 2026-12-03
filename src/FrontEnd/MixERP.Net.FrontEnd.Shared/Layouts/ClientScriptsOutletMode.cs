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

namespace MixERP.Net.FrontEnd
{
    /// <summary>
    ///     What a <see cref="ClientScriptsOutlet" /> renders.
    /// </summary>
    public enum ClientScriptsOutletMode
    {
        /// <summary>The startup scripts in place and the meta tags through its own &lt;HeadContent&gt;.</summary>
        All = 0,

        /// <summary>Only the meta tags, in place (put it inside a &lt;HeadContent&gt;).</summary>
        Head = 1,

        /// <summary>Only the startup scripts, in place.</summary>
        Scripts = 2
    }
}
