/**
 * CampusCater — browser geolocation + Google Maps embed helpers (no API key).
 */
(function () {
    'use strict';

    function setStatus(el, message, tone) {
        if (!el) return;
        el.textContent = message;
        el.classList.remove('text-muted', 'text-success', 'text-danger');
        if (tone === 'success') el.classList.add('text-success');
        else if (tone === 'error') el.classList.add('text-danger');
        else el.classList.add('text-muted');
    }

    function parseCoord(value) {
        if (value === null || value === undefined) return null;
        var n = parseFloat(String(value).trim());
        return Number.isFinite(n) ? n : null;
    }

    function readLatLng(latInput, lngInput) {
        return {
            lat: parseCoord(latInput && latInput.value),
            lng: parseCoord(lngInput && lngInput.value)
        };
    }

    function embedMapUrl(lat, lng) {
        return 'https://www.google.com/maps?q=' + encodeURIComponent(lat + ',' + lng) + '&z=12&output=embed';
    }

    function showGoogleMapEmbed(iframe, card, lat, lng) {
        if (!iframe || !card) return;
        if (lat === null || lng === null) {
            card.classList.add('d-none');
            iframe.removeAttribute('src');
            return;
        }
        iframe.src = embedMapUrl(lat, lng);
        card.classList.remove('d-none');
    }

    function initUseMyLocation(options) {
        var btn = options.button;
        var latInput = options.latInput;
        var lngInput = options.lngInput;
        var statusEl = options.statusEl;
        var onSuccess = options.onSuccess;

        if (!btn || !latInput || !lngInput) return;

        btn.addEventListener('click', function () {
            if (!navigator.geolocation) {
                setStatus(statusEl, 'Browser does not support geolocation.', 'error');
                return;
            }

            setStatus(statusEl, 'Getting your location...', 'muted');
            btn.disabled = true;

            navigator.geolocation.getCurrentPosition(
                function (position) {
                    var lat = position.coords.latitude;
                    var lng = position.coords.longitude;
                    latInput.value = lat.toFixed(6);
                    lngInput.value = lng.toFixed(6);
                    setStatus(statusEl, 'Location loaded successfully.', 'success');
                    btn.disabled = false;
                    if (typeof onSuccess === 'function') {
                        onSuccess(lat, lng);
                    }
                },
                function (error) {
                    btn.disabled = false;
                    if (error && error.code === 1) {
                        setStatus(statusEl, 'Location permission denied.', 'error');
                    } else {
                        setStatus(statusEl, 'Could not get your location. Enter coordinates manually or try again.', 'error');
                    }
                },
                { enableHighAccuracy: true, timeout: 15000, maximumAge: 60000 }
            );
        });
    }

    function bindMapFromInputs(latInput, lngInput, iframe, card) {
        function refresh() {
            var coords = readLatLng(latInput, lngInput);
            showGoogleMapEmbed(iframe, card, coords.lat, coords.lng);
        }

        if (latInput) latInput.addEventListener('change', refresh);
        if (lngInput) lngInput.addEventListener('change', refresh);
        if (latInput) latInput.addEventListener('blur', refresh);
        if (lngInput) lngInput.addEventListener('blur', refresh);

        refresh();
    }

    window.CampusCaterLocation = {
        initUseMyLocation: initUseMyLocation,
        showGoogleMapEmbed: showGoogleMapEmbed,
        bindMapFromInputs: bindMapFromInputs,
        parseCoord: parseCoord,
        readLatLng: readLatLng
    };
})();
