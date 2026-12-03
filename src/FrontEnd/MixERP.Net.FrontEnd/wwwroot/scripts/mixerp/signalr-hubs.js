/*
 * MixERP SignalR client façade (replaces the SignalR 2 generated proxy at /signalr/hubs).
 *
 * Built on @microsoft/signalr (wwwroot/lib/microsoft-signalr/signalr(.min).js, LibMan) and exposes the same surface the
 * MixERP scripts were written against:
 *
 *     $.connection.<hubName>.client.<method> = function (...) { ... };   // server → client (connection.on)
 *     $.connection.<hubName>.server.<method>(...);                       // client → server (connection.invoke)
 *     $.connection.hub.start().done(function () { ... });                // jQuery Deferred
 *
 * Differences from SignalR 2 that are handled here:
 *   - ASP.NET Core SignalR has one connection per hub (mapped at /signalr/<hubName>, relative to <base href>);
 *     $.connection.hub.start() starts the connection of every hub the page uses (a client handler was assigned or the
 *     server proxy was touched before start) and resolves when all of them are connected.
 *   - Server method names are camelCase in the scripts and PascalCase on the hubs:
 *     server.installUpdates() → invoke("InstallUpdates"), server.performEOD() → invoke("PerformEOD").
 *   - Client handlers assigned after start() are subscribed immediately (their hub is connected on demand), and a
 *     server call on a hub that is not connected yet connects it first.
 *   - Connections reconnect automatically (withAutomaticReconnect()).
 *
 * This file must load AFTER /bundles/scripts/master-page(.min).js: that bundle still contains the legacy
 * jquery.signalR.js, whose $.connection is replaced here ($.signalR / $.hubConnection of the old library are left
 * untouched but are not used by MixERP anymore).
 */
(function ($, window, document) {
    "use strict";

    if (!$) {
        return;
    }

    var signalR = window.signalR;

    if (!signalR || !signalR.HubConnectionBuilder) {
        if (window.console && window.console.error) {
            window.console.error("MixERP: @microsoft/signalr must be loaded before signalr-hubs.js.");
        }

        return;
    }

    // Hubs of the FrontEnd host (Hubs/BaseHub.cs, Hubs/UpdateHub.cs; Program.cs MapHub("/signalr/<name>")).
    var HubNames = ["baseHub", "updateHub"];

    // ===== MODULE WIRING POINT =====
    // Hubs of the module RCLs, mapped by their migration steps in Program.cs:
    //   BackOffice: app.MapHub<DbHub>("/signalr/dbHub")                    (Scripts/Admin/DatabaseBackup.ascx.js)
    //   Finance   : app.MapHub<DayOperationHub>("/signalr/dayOperationHub") (EODOperation)
    var ModuleHubs = ["dbHub", "dayOperationHub"];

    var hubs = {};
    var startDeferred = null;
    var callbacks = {
        starting: [],
        error: [],
        reconnecting: [],
        reconnected: [],
        disconnected: [],
        stateChanged: []
    };

    function fire(name, args) {
        var list = callbacks[name];

        for (var i = 0; i < list.length; i++) {
            try {
                list[i].apply(facade.hub, args || []);
            } catch (e) {
                if (window.console && window.console.error) {
                    window.console.error(e);
                }
            }
        }
    }

    function toServerMethodName(name) {
        return name.charAt(0).toUpperCase() + name.substring(1);
    }

    function getHubUrl(hubName) {
        return new URL("signalr/" + hubName, document.baseURI).toString();
    }

    function subscribe(hub, method) {
        if (hub.subscribed[method]) {
            return;
        }

        hub.subscribed[method] = true;

        hub.connection.on(method, function () {
            var handler = hub.clientMethods[method];

            if (typeof handler === "function") {
                handler.apply(hub.proxy, arguments);
            }
        });
    }

    function ensureConnection(hub) {
        if (hub.connection) {
            return hub.connection;
        }

        hub.connection = new signalR.HubConnectionBuilder()
            .withUrl(getHubUrl(hub.name))
            .withAutomaticReconnect()
            .configureLogging(facade.hub.logging ? signalR.LogLevel.Information : signalR.LogLevel.Warning)
            .build();

        Object.keys(hub.clientMethods).forEach(function (method) {
            subscribe(hub, method);
        });

        hub.connection.onreconnecting(function (error) {
            fire("reconnecting", [error, hub.name]);
            fire("stateChanged", [{ oldState: "connected", newState: "reconnecting", hubName: hub.name }]);
        });

        hub.connection.onreconnected(function (connectionId) {
            fire("reconnected", [connectionId, hub.name]);
            fire("stateChanged", [{ oldState: "reconnecting", newState: "connected", hubName: hub.name }]);
        });

        hub.connection.onclose(function (error) {
            hub.startPromise = null;

            if (error) {
                fire("error", [error, hub.name]);
            }

            fire("disconnected", [error, hub.name]);
            fire("stateChanged", [{ oldState: "connected", newState: "disconnected", hubName: hub.name }]);
        });

        return hub.connection;
    }

    function startHub(hub) {
        var connection = ensureConnection(hub);

        if (hub.startPromise && connection.state !== signalR.HubConnectionState.Disconnected) {
            return hub.startPromise;
        }

        hub.startPromise = connection.start().then(function () {
            fire("stateChanged", [{ oldState: "connecting", newState: "connected", hubName: hub.name }]);
        }, function (error) {
            hub.startPromise = null;
            fire("error", [error, hub.name]);
            throw error;
        });

        return hub.startPromise;
    }

    function invoke(hub, method, args) {
        var deferred = $.Deferred();

        startHub(hub).then(function () {
            return hub.connection.invoke.apply(hub.connection, [toServerMethodName(method)].concat(args));
        }).then(function (result) {
            deferred.resolveWith(hub.proxy, [result]);
        }, function (error) {
            fire("error", [error, hub.name]);
            deferred.rejectWith(hub.proxy, [error]);
        });

        return deferred.promise();
    }

    function createHub(hubName) {
        var hub = {
            name: hubName,
            used: false,
            connection: null,
            startPromise: null,
            clientMethods: {},
            subscribed: {}
        };

        var client = new Proxy(hub.clientMethods, {
            set: function (target, property, value) {
                target[property] = value;

                if (typeof property === "string") {
                    hub.used = true;

                    // Assigned after $.connection.hub.start(): subscribe now and connect the hub on demand.
                    if (startDeferred) {
                        ensureConnection(hub);
                        subscribe(hub, property);
                        startHub(hub).catch(function () {
                            return undefined;
                        });
                    } else if (hub.connection) {
                        subscribe(hub, property);
                    }
                }

                return true;
            }
        });

        var server = new Proxy({}, {
            get: function (target, property) {
                if (typeof property !== "string" || property === "then") {
                    return undefined;
                }

                hub.used = true;

                return function () {
                    return invoke(hub, property, Array.prototype.slice.call(arguments));
                };
            }
        });

        hub.proxy = {
            hubName: hubName,
            client: client,
            server: server,
            invoke: function (method) {
                return invoke(hub, method, Array.prototype.slice.call(arguments, 1));
            },
            on: function (method, handler) {
                client[method] = handler;
                return hub.proxy;
            }
        };

        Object.defineProperty(hub.proxy, "connection", {
            get: function () {
                return ensureConnection(hub);
            }
        });

        hubs[hubName] = hub;
        return hub;
    }

    function getState() {
        var names = Object.keys(hubs);
        var state = signalR.HubConnectionState.Disconnected;

        for (var i = 0; i < names.length; i++) {
            var connection = hubs[names[i]].connection;

            if (connection && connection.state === signalR.HubConnectionState.Connected) {
                state = signalR.HubConnectionState.Connected;
            }
        }

        return state;
    }

    function addCallback(name) {
        return function (handler) {
            if (typeof handler === "function") {
                callbacks[name].push(handler);
            }

            return facade.hub;
        };
    }

    var facade = {
        hub: {
            logging: false,
            url: getHubUrl(""),

            // SignalR 2: start([options], [callback]) → jQuery Deferred resolved when connected.
            start: function (options, callback) {
                if (typeof options === "function") {
                    callback = options;
                }

                if (startDeferred) {
                    if (typeof callback === "function") {
                        startDeferred.done(callback);
                    }

                    return startDeferred.promise();
                }

                startDeferred = $.Deferred();

                if (typeof callback === "function") {
                    startDeferred.done(callback);
                }

                fire("starting", []);

                var used = Object.keys(hubs).map(function (name) {
                    return hubs[name];
                }).filter(function (hub) {
                    return hub.used;
                });

                var deferred = startDeferred;

                Promise.all(used.map(startHub)).then(function () {
                    deferred.resolveWith(facade.hub, [facade.hub]);
                }, function (error) {
                    deferred.rejectWith(facade.hub, [error]);
                    startDeferred = null;
                });

                return deferred.promise();
            },

            stop: function () {
                var names = Object.keys(hubs);
                var stops = [];

                for (var i = 0; i < names.length; i++) {
                    var hub = hubs[names[i]];

                    if (hub.connection) {
                        hub.startPromise = null;
                        stops.push(hub.connection.stop());
                    }
                }

                startDeferred = null;

                var deferred = $.Deferred();
                Promise.all(stops).then(function () {
                    deferred.resolveWith(facade.hub, [facade.hub]);
                }, function (error) {
                    deferred.rejectWith(facade.hub, [error]);
                });

                return deferred.promise();
            },

            starting: addCallback("starting"),
            error: addCallback("error"),
            reconnecting: addCallback("reconnecting"),
            reconnected: addCallback("reconnected"),
            disconnected: addCallback("disconnected"),
            stateChanged: addCallback("stateChanged"),

            createHubProxy: function (hubName) {
                return (hubs[hubName] || createHub(hubName)).proxy;
            }
        }
    };

    Object.defineProperty(facade.hub, "state", {
        get: getState
    });

    HubNames.concat(ModuleHubs).forEach(function (hubName) {
        var hub = createHub(hubName);

        Object.defineProperty(facade, hubName, {
            enumerable: true,
            get: function () {
                return hub.proxy;
            }
        });
    });

    $.connection = facade;
}(window.jQuery, window, document));
