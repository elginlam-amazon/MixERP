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

using Microsoft.AspNetCore.Components;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.FrontEnd
{
    /// <summary>
    ///     Raw markup shared by the master layouts (BackendMaster, MixERPMaster; PageLoadHook: all four). Razor drops HTML comments (the IE
    ///     conditional comments) and HTML-encodes expressions inside &lt;script&gt;, so these blocks are emitted as
    ///     <see cref="MarkupString" />. Localized strings placed in JavaScript are JS-string encoded.
    /// </summary>
    internal static class MasterPageMarkup
    {
        internal static readonly MarkupString IEConditionalComments = new MarkupString(
            "<!--[if lt IE 9]>\n" +
            "        <script src=\"https://oss.maxcdn.com/html5shiv/3.7.2/html5shiv.min.js\"></script>\n" +
            "        <script src=\"https://oss.maxcdn.com/respond/1.4.2/respond.min.js\"></script>\n" +
            "    <![endif]-->\n" +
            "    <!--[if IE]>\n" +
            "        <style>\n" +
            "            .grid3 td { padding-left: 1px !important; }\n" +
            "        </style>\n" +
            "    <![endif]-->");

        /// <summary>
        ///     Replaces &lt;script src="/signalr/hubs"&gt;: the @microsoft/signalr client (LibMan) and the SignalR 2
        ///     proxy-compatible façade ($.connection.&lt;hub&gt;.client/.server, $.connection.hub.start()). The façade
        ///     must load after master-page(.min).js, whose bundled legacy jquery.signalR.js it overrides.
        /// </summary>
        internal static readonly MarkupString SignalRScripts = new MarkupString(
            "<script src=\"/lib/microsoft-signalr/signalr.min.js\"></script>\n" +
            "        <script src=\"/scripts/mixerp/signalr-hubs.js\"></script>");

        /// <summary>
        ///     Replaces the client-side page lifecycle of the &lt;asp:ScriptManager&gt; every master carried: the
        ///     ScriptManager emitted <c>Sys.Application.initialize()</c> at the end of the form, and Sys.Application then
        ///     raised its load event asynchronously, which calls the global <c>pageLoad()</c> function when the page
        ///     defines one (scrud.js: <c>initializeItemSelector()</c> + the <c>.item-selector</c>/<c>.preview</c>
        ///     colorbox bindings). Emitted at the end of the form, after the startup scripts, in the same position.
        ///     The hook that ran after each partial postback is ScrudForm's own <c>OnAfterRenderAsync</c>.
        /// </summary>
        internal static readonly MarkupString PageLoadHook = new MarkupString(
            "<script type=\"text/javascript\">\n" +
            "            window.setTimeout(function () {\n" +
            "                if (typeof pageLoad === \"function\") {\n" +
            "                    pageLoad();\n" +
            "                };\n" +
            "            }, 0);\n" +
            "        </script>");

        /// <summary>
        ///     The BackendMaster inline SignalR script (EOD termination signal → modal + notification; 100% → sign out).
        /// </summary>
        internal static MarkupString GetBackendTerminateScript()
        {
            string eodBegun = JavaScriptEncode(Titles.EODBegun);

            string script = "<script type=\"text/javascript\">\n" +
                            "            $(function () {\n" +
                            "                var started = false;\n" +
                            "\n" +
                            "                $.connection.baseHub.client.terminate = function (c, cat) {\n" +
                            "                    if (top.catalog !== cat) {\n" +
                            "                        return;\n" +
                            "                    };\n" +
                            "\n" +
                            "                    if (typeof terminateListener === \"function\") {\n" +
                            "                        terminateListener(c);\n" +
                            "                    };\n" +
                            "\n" +
                            "                    $(\"#EODModal .circular.segment h2\").html(c + \"%\");\n" +
                            "\n" +
                            "                    if (!started) {\n" +
                            "                        $(\"#EODModal\").modal(\"show\");\n" +
                            "\n" +
                            "                        var message = \"" + eodBegun + "\";\n" +
                            "                        var action = \"$('#EODModal').modal('show');\";\n" +
                            "                        addNotification(message, action);\n" +
                            "                        started = true;\n" +
                            "                    };\n" +
                            "\n" +
                            "                    if (c === 100) {\n" +
                            "                        window.location = \"/Site/Account/SignOut.aspx\";\n" +
                            "                    };\n" +
                            "                };\n" +
                            "\n" +
                            "                $.connection.hub.start().done(function () {\n" +
                            "                    if (typeof connectionListener === \"function\") {\n" +
                            "                        connectionListener();\n" +
                            "                    };\n" +
                            "                });;\n" +
                            "            });\n" +
                            "        </script>";

            return new MarkupString(script);
        }

        /// <summary>
        ///     The MixERPMaster inline SignalR script (red "1" label on #NotificationMenu, item appended to #Notification).
        /// </summary>
        internal static MarkupString GetMixERPMasterTerminateScript()
        {
            string eodBegun = JavaScriptEncode(Titles.EODBegun);

            string script = "<script type=\"text/javascript\">\n" +
                            "        $(function() {\n" +
                            "            var started = false;\n" +
                            "            $.connection.baseHub.client.terminate = function(c, cat) {\n" +
                            "                if (top.catalog !== cat) {\n" +
                            "                    return;\n" +
                            "                };\n" +
                            "                if (typeof terminateListener === \"function\") {\n" +
                            "                    terminateListener(c);\n" +
                            "                };\n" +
                            "                $(\"#EODModal .circular.segment h2\").html(c + \"%\");\n" +
                            "                if (!started) {\n" +
                            "                    $(\"#NotificationMenu span\").addClass(\"ui red label\").html(\"1\");\n" +
                            "                    $(\"#EODModal\").modal(\"show\");\n" +
                            "                    $(\"#Notification\").append(\"<div class=\\\"item\\\" onclick=\\\"$('#EODModal').modal('show');\\\">\" + \"" + eodBegun + "\" + \"</div>\");\n" +
                            "                    started = true;\n" +
                            "                };\n" +
                            "                if (c === 100) {\n" +
                            "                    window.location = \"/Site/Account/SignOut.aspx\";\n" +
                            "                };\n" +
                            "            };\n" +
                            "            $.connection.hub.start().done(function() {\n" +
                            "                if (typeof connectionListener === \"function\") {\n" +
                            "                    connectionListener();\n" +
                            "                };\n" +
                            "            });\n" +
                            "        });\n" +
                            "    </script>";

            return new MarkupString(script);
        }

        private static string JavaScriptEncode(string value)
        {
            return System.Web.HttpUtility.JavaScriptStringEncode(value ?? string.Empty);
        }
    }
}
