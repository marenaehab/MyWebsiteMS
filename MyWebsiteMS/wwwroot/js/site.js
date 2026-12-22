// ---------- Mobile menu ----------
const menuButton = document.getElementById("menuButton");
menuButton.addEventListener("click", () => {
    const isOpen = document.getElementById("menu").classList.toggle("open");
    menuButton.setAttribute("aria-expanded", isOpen);
});

// ---------- Feature 1: form validation ----------
// ASP.NET writes the rules from the Model on each input as data-val-... attributes.
// This function reads them and returns the error message, or "" if the value is fine.
function getError(input) {
    const rules = input.dataset;
    const value = input.value.trim();

    if (value === "") return rules.valRequired || "";
    if (rules.valNumber && isNaN(value)) return rules.valNumber;
    if (rules.valRange && (isNaN(value) || Number(value) < Number(rules.valRangeMin) || Number(value) > Number(rules.valRangeMax))) return rules.valRange;
    if (rules.valLength && (value.length < Number(rules.valLengthMin || 0) || value.length > Number(rules.valLengthMax))) return rules.valLength;
    if (rules.valRegex && !new RegExp("^(?:" + rules.valRegexPattern + ")$").test(value)) return rules.valRegex;
    if (rules.valEmail && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) return rules.valEmail;
    if (rules.valEqualto && input.value !== document.getElementById("Password").value) return rules.valEqualto;
    return "";
}

function showError(input) {
    const message = getError(input);
    const place = input.form.querySelector(`[data-valmsg-for="${input.name}"]`);
    if (place) place.textContent = message;
    input.classList.toggle("input-validation-error", message !== "");
    return message === "";
}

document.querySelectorAll("form[data-validate]").forEach(form => {
    form.noValidate = true; // use our messages, not the browser's
    const inputs = [...form.querySelectorAll("[data-val='true']")].filter(i => i.type !== "hidden" && i.type !== "checkbox");

    inputs.forEach(input => {
        input.addEventListener("change", () => showError(input));
        // a field that is already red is checked again on every key press
        input.addEventListener("input", () => {
            if (input.classList.contains("input-validation-error")) showError(input);
        });
    });

    form.addEventListener("submit", event => {
        const wrongInputs = inputs.filter(input => !showError(input));
        if (wrongInputs.length > 0) {
            event.preventDefault(); // stop the form from being sent
            wrongInputs[0].focus();
        }
    });
});

// ---------- Grade preview while the Admin types ----------
const gradePreview = document.getElementById("gradePreview");
if (gradePreview) {
    const battery = document.getElementById("BatteryHealth");
    const screenScore = document.getElementById("ScreenScore");
    const bodyScore = document.getElementById("BodyScore");

    const updateGrade = () => {
        let grade = "?";
        if (battery.value && screenScore.value && bodyScore.value) {
            const lowest = Math.min(screenScore.value, bodyScore.value);
            if (battery.value >= 85 && lowest >= 4) grade = "A";
            else if (battery.value >= 70 && lowest >= 3) grade = "B";
            else grade = "C";
        }
        gradePreview.textContent = grade;
        gradePreview.className = "grade grade-" + grade;
    };

    [battery, screenScore, bodyScore].forEach(input => input.addEventListener("input", updateGrade));
    updateGrade();
}

// ---------- Photo: check the file and show it before saving ----------
const photoInput = document.getElementById("photo");
if (photoInput) {
    const photoPreview = document.getElementById("photoPreview");
    const photoError = document.querySelector('[data-valmsg-for="photo"]');
    const oldPhoto = photoPreview.getAttribute("src"); // the current photo on Edit, or null

    photoInput.addEventListener("change", () => {
        const file = photoInput.files[0];
        let message = "";

        if (file && !["image/jpeg", "image/png", "image/webp"].includes(file.type)) {
            message = "Choose a JPG, PNG or WEBP image.";
        } else if (file && file.size > 2 * 1024 * 1024) {
            message = "The photo must be 2 MB or smaller.";
        }

        photoError.textContent = message;
        if (message !== "") photoInput.value = ""; // drop the wrong file so it is not sent

        if (file && message === "") {
            // URL.createObjectURL lets the page show a file from the computer without uploading it
            photoPreview.src = URL.createObjectURL(file);
            photoPreview.hidden = false;
        } else if (oldPhoto) {
            photoPreview.src = oldPhoto;
        } else {
            photoPreview.hidden = true;
        }
    });
}

// ---------- Feature 2: live filter and compare, with no page refresh ----------
const deviceGrid = document.getElementById("deviceGrid");
if (deviceGrid) {
    const cards = [...deviceGrid.querySelectorAll(".card")];
    const searchBox = document.getElementById("searchBox");
    const typeFilter = document.getElementById("typeFilter");
    const gradeFilter = document.getElementById("gradeFilter");

    const filterCards = () => {
        const text = searchBox.value.trim().toLowerCase();
        let visible = 0;
        cards.forEach(card => {
            const data = card.dataset;
            const matches =
                (data.name + " " + data.brand).toLowerCase().includes(text) &&
                (typeFilter.value === "" || data.type === typeFilter.value) &&
                (gradeFilter.value === "" || data.grade === gradeFilter.value);
            card.hidden = !matches;
            if (matches) visible++;
        });
        document.getElementById("resultCount").textContent = visible + " of " + cards.length + " devices";
    };

    [searchBox, typeFilter, gradeFilter].forEach(box => box.addEventListener("input", filterCards));
    filterCards();

    // Compare: add or remove up to two devices
    let chosen = [];

    const addLine = (parent, tag, text) => {
        const element = document.createElement(tag);
        element.textContent = text; // textContent is safe: it never runs HTML
        parent.append(element);
        return element;
    };

    const drawCompare = () => {
        const list = document.getElementById("compareList");
        list.replaceChildren();
        chosen.forEach(card => {
            const data = card.dataset;
            const item = addLine(list, "div", "");
            item.className = "compare-item";
            addLine(item, "h3", data.name);
            addLine(item, "p", "Grade " + data.grade + ", " + data.price);
            addLine(item, "p", "Battery " + data.battery + "%");
            addLine(item, "p", "Screen " + data.screen + " of 5, body " + data.body + " of 5");
            const removeButton = addLine(item, "button", "Remove");
            removeButton.type = "button";
            removeButton.className = "btn btn-light";
            removeButton.addEventListener("click", () => toggleCompare(card));
        });
        cards.forEach(card => {
            const isChosen = chosen.includes(card);
            const button = card.querySelector(".compare-button");
            button.textContent = isChosen ? "Remove from compare" : "Compare";
            button.disabled = !isChosen && chosen.length === 2;
        });
        document.getElementById("comparePanel").hidden = chosen.length === 0;
        document.getElementById("compareHint").textContent =
            chosen.length === 1 ? "Choose one more device." : "Remove a device to choose another.";
    };

    const toggleCompare = card => {
        chosen = chosen.includes(card) ? chosen.filter(c => c !== card) : [...chosen, card];
        drawCompare();
    };

    cards.forEach(card => card.querySelector(".compare-button").addEventListener("click", () => toggleCompare(card)));
}
