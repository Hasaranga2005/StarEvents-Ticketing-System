document.addEventListener("DOMContentLoaded", function () {
    // Toggle password visibility
    const togglePasswordIcons = document.querySelectorAll(".toggle-password");

    togglePasswordIcons.forEach(icon => {
        icon.addEventListener("click", function () {
            const input = this.previousElementSibling;
            const type = input.getAttribute("type") === "password" ? "text" : "password";
            input.setAttribute("type", type);
            this.innerHTML = type === "password"
                ? '<i class="bi bi-eye-fill"></i>'
                : '<i class="bi bi-eye-slash-fill"></i>';
        });
    });

    // Password strength indicator
    const passwordInput = document.querySelector("#PasswordHash");
    const strengthText = document.querySelector("#strength-text");

    if (passwordInput && strengthText) {
        passwordInput.addEventListener("input", function () {
            const val = passwordInput.value;
            let strength = "Weak";
            const strongRegex = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&]).{8,}$/;
            const mediumRegex = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{6,}$/;

            if (strongRegex.test(val)) strength = "Strong";
            else if (mediumRegex.test(val)) strength = "Medium";
            else strength = "Weak";

            strengthText.textContent = strength;

            if (strength === "Strong") strengthText.style.color = "green";
            else if (strength === "Medium") strengthText.style.color = "orange";
            else strengthText.style.color = "red";
        });
    }
});
