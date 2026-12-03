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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using Newtonsoft.Json;

namespace MixERP.Net.Common
{
    /// <summary>
    ///     Per-request / per-circuit registry of client-side page artifacts. Replaces the WebForms
    ///     <c>ScriptManager.RegisterStartupScript</c> and <c>Page.Header.Controls.Add(HtmlMeta)</c> APIs.
    ///     Register it scoped in the host (<c>builder.Services.AddScoped&lt;ClientPageRegistry&gt;()</c>); render
    ///     <see cref="RenderHead" /> inside <c>&lt;HeadContent&gt;</c>, <see cref="RenderScripts" /> at the end of
    ///     the layout for static rendering, and call <see cref="FlushAsync" /> from <c>OnAfterRenderAsync</c> in
    ///     interactive components so scripts registered after the first render still execute (once).
    /// </summary>
    public sealed class ClientPageRegistry
    {
        private readonly object syncRoot = new object();
        private readonly List<KeyValuePair<string, string>> scripts = new List<KeyValuePair<string, string>>();
        private readonly HashSet<string> scriptKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> deliveredKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<KeyValuePair<string, string>> metaTags = new List<KeyValuePair<string, string>>();

        /// <summary>
        ///     Raised when a script or a meta tag is registered, so a host layout can re-render.
        /// </summary>
        public event EventHandler Changed;

        public IReadOnlyList<KeyValuePair<string, string>> Scripts
        {
            get
            {
                lock (this.syncRoot)
                {
                    return this.scripts.ToArray();
                }
            }
        }

        public IReadOnlyList<KeyValuePair<string, string>> MetaTags
        {
            get
            {
                lock (this.syncRoot)
                {
                    return this.metaTags.ToArray();
                }
            }
        }

        /// <summary>
        ///     Registers a startup script block. Like ScriptManager, a second registration with the same key is ignored.
        /// </summary>
        /// <param name="key">Unique key of the script block.</param>
        /// <param name="markup">The complete markup to emit (a &lt;script&gt; element or raw markup).</param>
        /// <returns>True if the script was added, false if the key was already registered.</returns>
        public bool RegisterStartupScript(string key, string markup)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            lock (this.syncRoot)
            {
                if (!this.scriptKeys.Add(key))
                {
                    return false;
                }

                this.scripts.Add(new KeyValuePair<string, string>(key, markup ?? string.Empty));
            }

            this.Changed?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public bool IsStartupScriptRegistered(string key)
        {
            lock (this.syncRoot)
            {
                return key != null && this.scriptKeys.Contains(key);
            }
        }

        public void AddMeta(string name, string content)
        {
            lock (this.syncRoot)
            {
                this.metaTags.Add(new KeyValuePair<string, string>(name, content));
            }

            this.Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        ///     Renders the registered &lt;meta name content&gt; tags. Place inside &lt;HeadContent&gt;.
        /// </summary>
        [CLSCompliant(false)]
        public RenderFragment RenderHead()
        {
            return builder =>
            {
                foreach (KeyValuePair<string, string> meta in this.MetaTags)
                {
                    builder.OpenElement(0, "meta");
                    builder.AddAttribute(1, "name", meta.Key);
                    builder.AddAttribute(2, "content", meta.Value);
                    builder.CloseElement();
                }
            };
        }

        /// <summary>
        ///     Renders the registered startup scripts as markup (static server rendering). Rendered scripts are marked
        ///     delivered so <see cref="FlushAsync" /> does not execute them a second time.
        /// </summary>
        [CLSCompliant(false)]
        public RenderFragment RenderScripts()
        {
            return builder => this.RenderScriptsTo(builder);
        }

        private void RenderScriptsTo(RenderTreeBuilder builder)
        {
            KeyValuePair<string, string>[] snapshot;

            lock (this.syncRoot)
            {
                snapshot = this.scripts.ToArray();

                foreach (KeyValuePair<string, string> script in snapshot)
                {
                    this.deliveredKeys.Add(script.Key);
                }
            }

            foreach (KeyValuePair<string, string> script in snapshot)
            {
                builder.AddMarkupContent(0, script.Value);
            }
        }

        /// <summary>
        ///     Executes, through JS interop, every registered script that has not been delivered yet. Each script runs
        ///     exactly once. The markup is parsed into a DOM fragment and appended to the document body, so both inline
        ///     &lt;script&gt; blocks and &lt;script src&gt; references execute.
        /// </summary>
        [CLSCompliant(false)]
        public async Task FlushAsync(IJSRuntime js)
        {
            if (js == null)
            {
                throw new ArgumentNullException(nameof(js));
            }

            List<KeyValuePair<string, string>> pending;

            lock (this.syncRoot)
            {
                pending = this.scripts.Where(s => !this.deliveredKeys.Contains(s.Key)).ToList();

                foreach (KeyValuePair<string, string> script in pending)
                {
                    this.deliveredKeys.Add(script.Key);
                }
            }

            foreach (KeyValuePair<string, string> script in pending)
            {
                string encodedMarkup = JsonConvert.SerializeObject(script.Value);
                string injector = "(function(m){document.body.appendChild(document.createRange().createContextualFragment(m));})(" + encodedMarkup + ");";
                await js.InvokeVoidAsync("eval", injector);
            }
        }
    }
}
