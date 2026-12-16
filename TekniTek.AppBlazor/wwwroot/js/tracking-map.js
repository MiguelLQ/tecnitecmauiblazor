(function () {
    const TECHNICIAN_FOLLOW_ZOOM = 18;
    const DEMO_TRIP_DURATION_MS = 45000;
    let activeMap = null;
    let activeMapContainerId = null;
    let activeAnimationFrame = null;
    let activeMapResizeObserver = null;
    let activeMapResizeHandler = null;
    let leafletLoadTask = null;

    function setStatus(statusElement, message) {
        statusElement.textContent = message;
        statusElement.hidden = message.length === 0;
    }

    function loadLeaflet() {
        if (window.L) {
            return Promise.resolve();
        }

        if (leafletLoadTask) {
            return leafletLoadTask;
        }

        leafletLoadTask = new Promise((resolve, reject) => {
            let stylesheet;
            let script;
            let settled = false;
            const timeout = window.setTimeout(
                () => finish(new Error("La carga de Leaflet superó el tiempo de espera.")),
                15000
            );

            function finish(error) {
                if (settled) {
                    return;
                }

                settled = true;
                window.clearTimeout(timeout);
                if (error) {
                    stylesheet?.remove();
                    script?.remove();
                    reject(error);
                } else {
                    resolve();
                }
            }

            stylesheet = document.createElement("link");
            stylesheet.rel = "stylesheet";
            stylesheet.href = "https://unpkg.com/leaflet@1.9.4/dist/leaflet.css";
            stylesheet.onload = () => {
                script = document.createElement("script");
                script.src = "https://unpkg.com/leaflet@1.9.4/dist/leaflet.js";
                script.onload = () => finish();
                script.onerror = () => finish(new Error("No se pudo descargar Leaflet."));
                document.body.appendChild(script);
            };
            stylesheet.onerror = () => finish(new Error("No se pudo descargar el estilo de Leaflet."));
            document.head.appendChild(stylesheet);
        });

        return leafletLoadTask;
    }

    function createMarkerIcon(kind) {
        const isTechnician = kind === "tech";
        const iconContent = isTechnician
            ? '<circle cx="6" cy="17" r="2.5"/><circle cx="18" cy="17" r="2.5"/><path d="M6 17h3l2-5h4l3 5"/><path d="m11 12-2-3h5l3 3h2l2-3"/><path d="m11 12-1 3h5"/>'
            : '<path d="m3 10 9-7 9 7v10a1 1 0 0 1-1 1h-5v-6H9v6H4a1 1 0 0 1-1-1Z"/>';
        const className = isTechnician
            ? "tracking-map-pin tracking-map-pin--tech"
            : "tracking-map-pin";
        const size = isTechnician ? 40 : 34;

        return L.divIcon({
            className: "tracking-map-marker-icon",
            html: `<span class="${className}" aria-hidden="true"><svg viewBox="0 0 24 24">${iconContent}</svg></span>`,
            iconSize: [size, size],
            iconAnchor: [size / 2, size / 2]
        });
    }

    function stopRouteAnimation() {
        if (activeAnimationFrame !== null) {
            window.cancelAnimationFrame(activeAnimationFrame);
            activeAnimationFrame = null;
        }
    }

    function stopMapResizeObserver() {
        activeMapResizeObserver?.disconnect();
        activeMapResizeObserver = null;

        if (activeMapResizeHandler) {
            window.removeEventListener("resize", activeMapResizeHandler);
            activeMapResizeHandler = null;
        }
    }

    function observeTrackingMapLayout(map, container) {
        const screen = container.closest(".tracking");
        const bottomPanel = screen?.querySelector(".tracking__bottom");
        if (!screen || !bottomPanel) {
            return;
        }

        let lastWidth = -1;
        let lastHeight = -1;
        const updateBounds = () => {
            if (activeMap !== map) {
                return;
            }

            const bottomInset = Math.max(
                0,
                Math.round(screen.getBoundingClientRect().bottom - bottomPanel.getBoundingClientRect().top)
            );
            const bottomValue = `${bottomInset}px`;
            if (container.style.bottom !== bottomValue) {
                container.style.bottom = bottomValue;
            }

            const { width, height } = container.getBoundingClientRect();
            if (width !== lastWidth || height !== lastHeight) {
                lastWidth = width;
                lastHeight = height;
                map.invalidateSize({ pan: false });
            }
        };

        if (typeof ResizeObserver !== "undefined") {
            activeMapResizeObserver = new ResizeObserver(updateBounds);
            activeMapResizeObserver.observe(screen);
            activeMapResizeObserver.observe(bottomPanel);
            activeMapResizeObserver.observe(container);
        }

        activeMapResizeHandler = updateBounds;
        window.addEventListener("resize", updateBounds);
        updateBounds();
    }

    function animateTechnician(map, marker, coordinates) {
        stopRouteAnimation();

        const points = coordinates.map(([longitude, latitude]) => L.latLng(latitude, longitude));
        if (points.length < 2) {
            return;
        }

        const cumulativeDistances = [0];
        for (let index = 1; index < points.length; index += 1) {
            cumulativeDistances.push(
                cumulativeDistances[index - 1] + map.distance(points[index - 1], points[index])
            );
        }

        const totalDistance = cumulativeDistances[cumulativeDistances.length - 1];
        if (totalDistance <= 0) {
            return;
        }

        map.setView(points[0], TECHNICIAN_FOLLOW_ZOOM, { animate: false });
        marker.setLatLng(points[0]);

        let startedAt = null;
        let segmentIndex = 1;
        function move(timestamp) {
            if (activeMap !== map) {
                activeAnimationFrame = null;
                return;
            }

            startedAt ??= timestamp;
            const progress = Math.min((timestamp - startedAt) / DEMO_TRIP_DURATION_MS, 1);
            const distanceAlongRoute = totalDistance * progress;

            while (
                segmentIndex < cumulativeDistances.length - 1 &&
                cumulativeDistances[segmentIndex] < distanceAlongRoute
            ) {
                segmentIndex += 1;
            }

            const segmentStartDistance = cumulativeDistances[segmentIndex - 1];
            const segmentLength = cumulativeDistances[segmentIndex] - segmentStartDistance;
            const segmentProgress = segmentLength === 0
                ? 0
                : (distanceAlongRoute - segmentStartDistance) / segmentLength;
            const start = points[segmentIndex - 1];
            const end = points[segmentIndex];
            const position = L.latLng(
                start.lat + (end.lat - start.lat) * segmentProgress,
                start.lng + (end.lng - start.lng) * segmentProgress
            );

            marker.setLatLng(position);

            const pointOnScreen = map.latLngToContainerPoint(position);
            const mapSize = map.getSize();
            if (
                pointOnScreen.x < mapSize.x * 0.3 ||
                pointOnScreen.x > mapSize.x * 0.7 ||
                pointOnScreen.y < mapSize.y * 0.3 ||
                pointOnScreen.y > mapSize.y * 0.7
            ) {
                map.panTo(position, { animate: false });
            }

            if (progress < 1) {
                activeAnimationFrame = window.requestAnimationFrame(move);
            } else {
                activeAnimationFrame = null;
            }
        }

        activeAnimationFrame = window.requestAnimationFrame(move);
    }

    async function addRoute(map, technician, client, statusElement, technicianMarker, technicianLabel) {
        const coordinates = `${technician.longitude},${technician.latitude};${client.longitude},${client.latitude}`;
        const routeUrl = `https://router.project-osrm.org/route/v1/driving/${coordinates}?overview=full&geometries=geojson`;
        const controller = new AbortController();
        const timeout = window.setTimeout(() => controller.abort(), 10000);

        try {
            const response = await fetch(routeUrl, { signal: controller.signal });
            if (!response.ok) {
                throw new Error(`El servicio de rutas respondió ${response.status}.`);
            }

            const result = await response.json();
            if (result.code !== "Ok" || !result.routes?.length) {
                throw new Error("El servicio no encontró una ruta por calles.");
            }

            if (activeMap !== map) {
                return;
            }

            L.geoJSON(result.routes[0].geometry, {
                interactive: false,
                style: {
                    color: "#2563eb",
                    opacity: 0.95,
                    weight: 5
                }
            }).addTo(map);

            const durationElement = document.getElementById("tracking-route-duration");
            const distanceElement = document.getElementById("tracking-route-distance");
            const durationMinutes = Math.max(1, Math.round(result.routes[0].duration / 60));
            if (durationElement && distanceElement) {
                durationElement.textContent = `${durationMinutes} min`;
                distanceElement.textContent = `(${Math.round(result.routes[0].distance)} m)`;
            }
            technicianMarker.setTooltipContent(`${technicianLabel} • ${durationMinutes} min`);
            animateTechnician(map, technicianMarker, result.routes[0].geometry.coordinates);
        } catch (error) {
            if (activeMap !== map) {
                return;
            }

            console.warn("No se pudo calcular la ruta de demostración.", error);
            const durationElement = document.getElementById("tracking-route-duration");
            const distanceElement = document.getElementById("tracking-route-distance");
            if (durationElement && distanceElement) {
                durationElement.textContent = "No disponible";
                distanceElement.textContent = "(sin ruta)";
            }
            const fallbackCoordinates = [
                [technician.longitude, technician.latitude],
                [client.longitude, client.latitude]
            ];
            L.polyline(fallbackCoordinates.map(([longitude, latitude]) => [latitude, longitude]), {
                color: "#2563eb",
                dashArray: "7 8",
                opacity: 0.9,
                weight: 5
            }).addTo(map);
            setStatus(statusElement, "No se pudo calcular la ruta por calles; se muestra una referencia directa.");
            animateTechnician(map, technicianMarker, fallbackCoordinates);
        } finally {
            window.clearTimeout(timeout);
        }
    }

    window.tecniGo.initTrackingMap = async function (containerId, options) {
        const container = document.getElementById(containerId);
        const statusElement = document.getElementById(`${containerId}-status`);

        if (!container || !statusElement) {
            throw new Error("No se encontró el contenedor del mapa de seguimiento.");
        }

        setStatus(statusElement, "Cargando mapa…");

        try {
            await loadLeaflet();
        } catch (error) {
            leafletLoadTask = null;
            console.error("No se pudo iniciar Leaflet.", error);
            setStatus(statusElement, "No se pudo cargar el mapa. Comprueba tu conexión a internet.");
            return;
        }

        stopMapResizeObserver();
        if (activeMap) {
            activeMap.remove();
            activeMap = null;
        }

        const technician = options.technicianLocation;
        const client = options.clientLocation;
        const map = L.map(container, {
            attributionControl: true,
            zoomControl: false
        });

        activeMap = map;
        activeMapContainerId = containerId;
        stopRouteAnimation();

        const tiles = L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
            detectRetina: true,
            maxZoom: 19,
            updateWhenIdle: true
        });

        tiles.on("tileload", () => {
            if (activeMap === map && statusElement.textContent === "Cargando mapa…") {
                setStatus(statusElement, "");
            }
        });
        tiles.on("tileerror", () => {
            if (activeMap === map && statusElement.textContent === "Cargando mapa…") {
                setStatus(statusElement, "No se pudieron cargar las calles. Comprueba tu conexión.");
            }
        });
        tiles.addTo(map);

        L.marker([client.latitude, client.longitude], {
            icon: createMarkerIcon("home")
        })
            .bindTooltip(options.clientLabel, {
                className: "tracking-map-label",
                direction: "top",
                offset: [0, -12],
                permanent: true
            })
            .addTo(map);

        const technicianMarker = L.marker([technician.latitude, technician.longitude], {
            icon: createMarkerIcon("tech")
        })
            .bindTooltip(options.technicianLabel, {
                className: "tracking-map-label",
                direction: "top",
                offset: [0, -15],
                permanent: true
            })
            .addTo(map);

        map.setView([technician.latitude, technician.longitude], TECHNICIAN_FOLLOW_ZOOM);
        observeTrackingMapLayout(map, container);

        void addRoute(map, technician, client, statusElement, technicianMarker, options.technicianLabel);
    };

    window.tecniGo.disposeTrackingMap = function (containerId) {
        if (activeMap && activeMapContainerId === containerId) {
            stopRouteAnimation();
            stopMapResizeObserver();
            activeMap.remove();
            activeMap = null;
            activeMapContainerId = null;
        }
    };

    // Mapa de una solicitud del cliente: punto de la solicitud y ubicación actual con ruta por calles.
    let activeRequestMap = null;
    let activeRequestContainerId = null;

    async function addRequestRoute(map, origin, request, statusElement, containerId) {
        const distanceElement = document.getElementById(`${containerId}-distance`);
        const durationElement = document.getElementById(`${containerId}-duration`);
        const coordinates = `${origin.longitude},${origin.latitude};${request.longitude},${request.latitude}`;
        const routeUrl = `https://router.project-osrm.org/route/v1/driving/${coordinates}?overview=full&geometries=geojson`;
        const controller = new AbortController();
        const timeout = window.setTimeout(() => controller.abort(), 10000);

        try {
            const response = await fetch(routeUrl, { signal: controller.signal });
            if (!response.ok) {
                throw new Error(`El servicio de rutas respondió ${response.status}.`);
            }

            const result = await response.json();
            if (result.code !== "Ok" || !result.routes?.length) {
                throw new Error("El servicio no encontró una ruta por calles.");
            }

            if (activeRequestMap !== map) {
                return;
            }

            const route = result.routes[0];
            L.geoJSON(route.geometry, {
                interactive: false,
                style: {
                    color: "#2563eb",
                    opacity: 0.95,
                    weight: 5
                }
            }).addTo(map);

            const bounds = L.latLngBounds(
                route.geometry.coordinates.map(([longitude, latitude]) => [latitude, longitude])
            );
            map.fitBounds(bounds.pad(0.15));

            if (distanceElement) {
                distanceElement.textContent = route.distance >= 1000
                    ? `${(route.distance / 1000).toFixed(1)} km`
                    : `${Math.round(route.distance)} m`;
            }
            if (durationElement) {
                durationElement.textContent = `${Math.max(1, Math.round(route.duration / 60))} min`;
            }
        } catch (error) {
            if (activeRequestMap !== map) {
                return;
            }

            console.warn("No se pudo calcular la ruta de la solicitud.", error);
            L.polyline(
                [
                    [origin.latitude, origin.longitude],
                    [request.latitude, request.longitude]
                ],
                {
                    color: "#2563eb",
                    dashArray: "7 8",
                    opacity: 0.9,
                    weight: 5
                }
            ).addTo(map);
            if (distanceElement) {
                distanceElement.textContent = "Ruta no disponible";
            }
            if (durationElement) {
                durationElement.textContent = "";
            }
            if (statusElement) {
                setStatus(statusElement, "No se pudo calcular la ruta por calles; se muestra una referencia directa.");
            }
        } finally {
            window.clearTimeout(timeout);
        }
    }

    window.tecniGo.initRequestMap = async function (containerId, options) {
        const container = document.getElementById(containerId);
        if (!container) {
            throw new Error("No se encontró el contenedor del mapa de la solicitud.");
        }

        const statusElement = document.getElementById(`${containerId}-status`);
        if (statusElement) {
            setStatus(statusElement, "Cargando mapa…");
        }

        try {
            await loadLeaflet();
        } catch (error) {
            leafletLoadTask = null;
            console.error("No se pudo iniciar Leaflet.", error);
            if (statusElement) {
                setStatus(statusElement, "No se pudo cargar el mapa. Comprueba tu conexión a internet.");
            }
            return;
        }

        if (activeRequestMap) {
            activeRequestMap.remove();
            activeRequestMap = null;
        }

        const request = options.requestLocation;
        const origin = options.originLocation;
        const map = L.map(container, {
            attributionControl: true,
            zoomControl: false
        });

        activeRequestMap = map;
        activeRequestContainerId = containerId;

        const tiles = L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
            detectRetina: true,
            maxZoom: 19,
            updateWhenIdle: true
        });

        tiles.on("tileload", () => {
            if (activeRequestMap === map && statusElement && statusElement.textContent === "Cargando mapa…") {
                setStatus(statusElement, "");
            }
        });
        tiles.on("tileerror", () => {
            if (activeRequestMap === map && statusElement && statusElement.textContent === "Cargando mapa…") {
                setStatus(statusElement, "No se pudieron cargar las calles. Comprueba tu conexión.");
            }
        });
        tiles.addTo(map);

        L.marker([request.latitude, request.longitude], {
            icon: createMarkerIcon("home")
        })
            .bindTooltip(options.requestLabel || "Ubicación de la solicitud", {
                className: "tracking-map-label",
                direction: "top",
                offset: [0, -12],
                permanent: true
            })
            .addTo(map);

        if (origin) {
            L.marker([origin.latitude, origin.longitude], {
                icon: createMarkerIcon("tech")
            })
                .bindTooltip(options.originLabel || "Tu ubicación", {
                    className: "tracking-map-label",
                    direction: "top",
                    offset: [0, -15],
                    permanent: true
                })
                .addTo(map);

            const bounds = L.latLngBounds([
                [request.latitude, request.longitude],
                [origin.latitude, origin.longitude]
            ]);
            map.fitBounds(bounds.pad(0.3));
            void addRequestRoute(map, origin, request, statusElement, containerId);
        } else {
            map.setView([request.latitude, request.longitude], 16);
            if (statusElement) {
                setStatus(statusElement, "Activa la ubicación para ver la ruta desde dónde estás.");
            }
        }

        window.setTimeout(() => {
            if (activeRequestMap === map) {
                map.invalidateSize();
            }
        }, 250);
    };

    window.tecniGo.disposeRequestMap = function (containerId) {
        if (activeRequestMap && activeRequestContainerId === containerId) {
            activeRequestMap.remove();
            activeRequestMap = null;
            activeRequestContainerId = null;
        }
    };
})();
