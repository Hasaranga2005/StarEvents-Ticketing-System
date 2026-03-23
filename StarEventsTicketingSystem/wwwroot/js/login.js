document.addEventListener("DOMContentLoaded", function () {
    const togglePassword = document.querySelector(".toggle-password");
    const passwordInput = document.querySelector("#password");

    togglePassword.addEventListener("click", function () {
        const type = passwordInput.getAttribute("type") === "password" ? "text" : "password";
        passwordInput.setAttribute("type", type);
        this.innerHTML = type === "password"
            ? '<i class="bi bi-eye-fill"></i>'
            : '<i class="bi bi-eye-slash-fill"></i>';
    });

    document.addEventListener("DOMContentLoaded", function () {
        const registerLink = document.querySelector(".register-link");
        registerLink.addEventListener("mouseenter", () => {
            registerLink.setAttribute("title", "Click to create a new StarEvents account!");
        });
    });

});
