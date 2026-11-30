// Dependent Region -> Site -> Building selections on the request form.
// Options are loaded from the JSON API. The server re-checks the combination on submit.
(function () {
  'use strict';

  var container = document.getElementById('location-picker');
  var region = document.getElementById('RegionId');
  var site = document.getElementById('SiteId');
  var building = document.getElementById('BuildingId');
  if (!container || !region || !site || !building) {
    return;
  }

  var baseUrl = container.getAttribute('data-base-url') || '/';

  function reset(select, placeholder, disabled) {
    select.innerHTML = '';
    var option = document.createElement('option');
    option.value = '';
    option.textContent = placeholder;
    select.appendChild(option);
    select.disabled = disabled;
  }

  function load(select, url, placeholder) {
    reset(select, 'Loading…', true);
    return fetch(url, { headers: { Accept: 'application/json' }, credentials: 'same-origin' })
      .then(function (response) {
        if (!response.ok) {
          throw new Error('Request failed with status ' + response.status);
        }
        return response.json();
      })
      .then(function (items) {
        reset(select, placeholder, false);
        items.forEach(function (item) {
          var option = document.createElement('option');
          option.value = item.id;
          option.textContent = item.name;
          select.appendChild(option);
        });
      })
      .catch(function () {
        reset(select, 'Could not load options. Refresh the page to try again.', true);
      });
  }

  // On first load, disable lists that have nothing to choose from yet.
  if (site.options.length <= 1) { site.disabled = true; }
  if (building.options.length <= 1) { building.disabled = true; }

  region.addEventListener('change', function () {
    reset(building, 'Select a site first', true);
    if (!region.value) {
      reset(site, 'Select a region first', true);
      return;
    }
    load(site, baseUrl + 'api/locations/regions/' + encodeURIComponent(region.value) + '/sites', 'Select a site');
  });

  site.addEventListener('change', function () {
    if (!site.value) {
      reset(building, 'Select a site first', true);
      return;
    }
    load(building, baseUrl + 'api/locations/sites/' + encodeURIComponent(site.value) + '/buildings', 'Select a building');
  });
})();
