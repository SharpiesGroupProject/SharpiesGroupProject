function togglePasswordVisibility(inputId, button) {
    const input = document.getElementById(inputId);
    const icon = button.querySelector("i");

    if (!input || !icon) {
        return;
    }

    if (input.type === "password") {
        input.type = "text";

        icon.classList.remove("bi-eye");
        icon.classList.add("bi-eye-slash");

        button.setAttribute("aria-label", "Hide password");
        button.setAttribute("title", "Hide password");
    }
    else {
        input.type = "password";

        icon.classList.remove("bi-eye-slash");
        icon.classList.add("bi-eye");

        button.setAttribute("aria-label", "Show password");
        button.setAttribute("title", "Show password");
    }
}
