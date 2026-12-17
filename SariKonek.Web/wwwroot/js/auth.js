document.addEventListener("DOMContentLoaded", () => {
    // Toggle password visibility without changing the submitted value.
    document.querySelectorAll("[data-password-toggle]").forEach((button) => {
        button.addEventListener("click", () => {
            const shell = button.closest(".input-shell");
            const input = shell?.querySelector("[data-password-input]");

            if (!input) {
                return;
            }

            const shouldShow = input.type === "password";
            input.type = shouldShow ? "text" : "password";

            button.setAttribute("aria-pressed", String(shouldShow));
            button.setAttribute(
                "aria-label",
                shouldShow ? "Hide password" : "Show password"
            );
        });
    });

    // Store registration requires additional store information.
    const accountTypeInputs = document.querySelectorAll("[data-account-type]");
    const storeFields = document.getElementById("storeFields");

    function updateAccountTypeFields() {
        if (!storeFields) {
            return;
        }

        const selectedType = document.querySelector(
            "[data-account-type]:checked"
        )?.value;

        const isStoreOwner = selectedType === "StoreOwner";

        storeFields.hidden = !isStoreOwner;

        storeFields.querySelectorAll("[data-store-required]").forEach((input) => {
            input.required = isStoreOwner;

            if (!isStoreOwner) {
                input.value = "";
            }
        });
    }

    accountTypeInputs.forEach((input) => {
        input.addEventListener("change", updateAccountTypeFields);
    });

    updateAccountTypeFields();
});