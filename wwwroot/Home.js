console.log("ServiceGo homepage loaded successfully!");

document.getElementById("cityBtn").addEventListener("click", function () {
    const city = document.getElementById("cityInput").value.trim();

    if (city === "") {
        alert("Please enter your city name!");
    } else {
        console.log("Searching for services in:", city);
        // Redirect to services page with city as parameter (future use)
        window.location.href = `search-resultszz.html?city=${encodeURIComponent(city)}`;
    }
});
// URL se city ka naam nikaalna
const params = new URLSearchParams(window.location.search);
const city = params.get('city') || 'Rawalpindi';

// Jab page load ho to heading me city ka naam likh do
document.addEventListener('DOMContentLoaded', () => {
    document.querySelector('.search-card h2').textContent =
        `Find Service Providers in ${city}`;
});
document.addEventListener('DOMContentLoaded', () => {
    document.getElementById('cityName').textContent = city;
});
