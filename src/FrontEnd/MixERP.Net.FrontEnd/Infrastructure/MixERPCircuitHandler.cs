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
using System.Net;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Http;
using MixERP.Net.FrontEnd.Base;
using Serilog;

namespace MixERP.Net.FrontEnd.Infrastructure
{
    /// <summary>
    ///     Gives every inbound circuit activity a request-like <see cref="HttpContext" /> (design decision 3) so the
    ///     libraries that read <c>HttpContextProvider.Current</c> (AppUsers, MixERPException.Handle, PageUtility)
    ///     keep working inside interactive Blazor components:
    ///     <list type="bullet">
    ///         <item><c>User</c> = the circuit user from <see cref="AuthenticationStateProvider" /> (cookie principal, Name = global login id).</item>
    ///         <item><c>RequestServices</c> = the circuit's DI scope.</item>
    ///         <item><c>Scheme</c>, <c>Host</c>, <c>PathBase</c>, <c>RemoteIpAddress</c>, <c>LocalIpAddress</c> = captured from the <c>/_blazor</c> connection request.</item>
    ///         <item><c>Path</c>/<c>QueryString</c> = the component's current location.</item>
    ///     </list>
    ///     It also captures the session values needed by circuits into the scoped <see cref="UserSessionSnapshot" />
    ///     (the connection request passes through <c>UseSession()</c>).
    /// </summary>
    [CLSCompliant(false)]
    public sealed class MixERPCircuitHandler : CircuitHandler
    {
        private readonly CircuitAwareHttpContextAccessor accessor;
        private readonly AuthenticationStateProvider authenticationStateProvider;
        private readonly NavigationManager navigation;
        private readonly IServiceProvider services;
        private readonly UserSessionSnapshot snapshot;
        private readonly object syncRoot = new object();

        private string scheme = "http";
        private HostString host;
        private PathString pathBase;
        private IPAddress remoteIpAddress;
        private IPAddress localIpAddress;
        private int remotePort;
        private int localPort;

        public MixERPCircuitHandler(IHttpContextAccessor accessor, AuthenticationStateProvider authenticationStateProvider,
            NavigationManager navigation, IServiceProvider services, UserSessionSnapshot snapshot)
        {
            this.accessor = accessor as CircuitAwareHttpContextAccessor;
            this.authenticationStateProvider = authenticationStateProvider;
            this.navigation = navigation;
            this.services = services;
            this.snapshot = snapshot;
        }

        public override int Order
        {
            get { return -100; }
        }

        public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            this.CaptureConnection();
            return Task.CompletedTask;
        }

        public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            // A reconnect arrives on a new /_blazor connection request: refresh the captured values.
            this.CaptureConnection();
            return Task.CompletedTask;
        }

        public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(Func<CircuitInboundActivityContext, Task> next)
        {
            return async context =>
            {
                HttpContext synthetic = await this.CreateCircuitContextAsync();
                CircuitAwareHttpContextAccessor.SetCircuitContext(synthetic);

                try
                {
                    await next(context);
                }
                finally
                {
                    CircuitAwareHttpContextAccessor.ClearCircuitContext();
                }
            };
        }

        private void CaptureConnection()
        {
            HttpContext connection = this.accessor != null ? this.accessor.RequestHttpContext : null;

            if (connection == null)
            {
                Log.Verbose("No connection request was available when the circuit was opened.");
                return;
            }

            lock (this.syncRoot)
            {
                this.scheme = connection.Request.Scheme;
                this.host = connection.Request.Host;
                this.pathBase = connection.Request.PathBase;
                this.remoteIpAddress = connection.Connection.RemoteIpAddress;
                this.localIpAddress = connection.Connection.LocalIpAddress;
                this.remotePort = connection.Connection.RemotePort;
                this.localPort = connection.Connection.LocalPort;
            }

            if (this.snapshot != null)
            {
                this.snapshot.Capture(connection);
            }
        }

        private async Task<HttpContext> CreateCircuitContextAsync()
        {
            ClaimsPrincipal user = null;

            try
            {
                AuthenticationState state = await this.authenticationStateProvider.GetAuthenticationStateAsync();
                user = state.User;
            }
            catch (InvalidOperationException ex)
            {
                // The authentication state is not yet available (circuit initialization in progress).
                Log.Verbose(ex, "The circuit authentication state is not available yet.");
            }

            var context = new DefaultHttpContext
            {
                RequestServices = this.services,
                User = user ?? new ClaimsPrincipal(new ClaimsIdentity())
            };

            lock (this.syncRoot)
            {
                context.Request.Scheme = this.scheme;

                if (this.host.HasValue)
                {
                    context.Request.Host = this.host;
                }

                context.Request.PathBase = this.pathBase;
                context.Connection.RemoteIpAddress = this.remoteIpAddress;
                context.Connection.LocalIpAddress = this.localIpAddress;
                context.Connection.RemotePort = this.remotePort;
                context.Connection.LocalPort = this.localPort;
            }

            this.SetLocation(context);

            return context;
        }

        private void SetLocation(HttpContext context)
        {
            try
            {
                Uri uri = new Uri(this.navigation.Uri);
                string relative = this.navigation.ToBaseRelativePath(this.navigation.Uri);
                int queryIndex = relative.IndexOfAny(new[] { '?', '#' });

                if (queryIndex >= 0)
                {
                    relative = relative.Substring(0, queryIndex);
                }

                context.Request.Path = new PathString("/" + relative);
                context.Request.QueryString = new QueryString(uri.Query);
            }
            catch (InvalidOperationException)
            {
                // NavigationManager not initialized yet (very early circuit activity): keep the root path.
                context.Request.Path = new PathString("/");
            }
            catch (ArgumentException)
            {
                context.Request.Path = new PathString("/");
            }
        }
    }
}
