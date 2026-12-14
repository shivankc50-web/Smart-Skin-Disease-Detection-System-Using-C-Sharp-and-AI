from fastapi import FastAPI, File, UploadFile, Form, HTTPException
from fastapi.middleware.cors import CORSMiddleware
import tensorflow as tf
import numpy as np
from PIL import Image
import io
import traceback

app = FastAPI(title="DermaAI Dual-Engine Backend")

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["*"],
    allow_headers=["*"],
)

# Dono trained .h5 models load karein
lesion_model = tf.keras.models.load_model("skin_disease_model.h5")
facial_model = tf.keras.models.load_model("facial_skin_model.h5")

# Alphabetical order mein class names
LESION_CLASSES = ["akiec", "bcc", "bkl", "df", "mel", "nv", "vasc"]
FACIAL_CLASSES = ["acne", "healthy"]

# Har disease ki full details, recommendations aur precautions
CONDITION_INFO = {
    "nv": {
        "full_name": "Melanocytic Nevi (Common Mole)",
        "severity": "Low Risk - Usually Benign",
        "color": "#2E7D32",
        "description": "A common, typically harmless pigmented spot formed by clusters of pigment-producing skin cells.",
        "recommendations": [
            "Monitor the mole monthly using the ABCDE rule (Asymmetry, Border, Color, Diameter, Evolving).",
            "Apply broad-spectrum SPF 30+ sunscreen daily before going outdoors.",
            "Capture a clear close-up photo every 3 months to track any size or color changes."
        ],
        "precautions": "Do not scratch, pick, or apply unverified acidic home remedies on the mole."
    },
    "mel": {
        "full_name": "Melanoma (High-Risk Lesion)",
        "severity": "High Priority - Consult Dermatologist",
        "color": "#C62828",
        "description": "A serious pigmented skin lesion that often shows irregular borders, uneven color shades, or rapid growth.",
        "recommendations": [
            "Schedule an in-person clinical dermoscopy checkup with a certified dermatologist promptly.",
            "Protect the skin area from direct UV sunlight exposure.",
            "Note any recent changes in size, shape, itching, or bleeding to share with your doctor."
        ],
        "precautions": "Do not ignore spreading dark pigmentation or delay professional medical evaluation."
    },
    "bkl": {
        "full_name": "Benign Keratosis-Like Lesion",
        "severity": "Low to Moderate Risk",
        "color": "#EF6C00",
        "description": "A non-cancerous surface skin growth commonly linked to cumulative sun exposure or skin aging.",
        "recommendations": [
            "Have a dermatologist confirm the spot during a routine skin check.",
            "Use a gentle, fragrance-free moisturizer and daily sun protection."
        ],
        "precautions": "Avoid harsh physical scrubs or picking at dry, raised skin patches."
    },
    "bcc": {
        "full_name": "Basal Cell Carcinoma Pattern",
        "severity": "High Priority - Medical Evaluation Needed",
        "color": "#C62828",
        "description": "A slow-growing skin lesion pattern that often appears as a pearly bump or non-healing sore on sun-exposed areas.",
        "recommendations": [
            "Consult a dermatologist for a proper clinical examination and biopsy if advised.",
            "Use high-SPF sunblock and protective clothing outdoors."
        ],
        "precautions": "Do not treat persistent non-healing bumps with over-the-counter creams."
    },
    "akiec": {
        "full_name": "Actinic Keratoses / Intraepithelial Lesion",
        "severity": "Moderate to High Risk",
        "color": "#D84315",
        "description": "Rough, scaly skin patches caused by long-term ultraviolet (UV) sun exposure that require medical monitoring.",
        "recommendations": [
            "Visit a dermatologist for targeted preventive skin evaluation.",
            "Apply SPF 50 broad-spectrum sunscreen every morning."
        ],
        "precautions": "Avoid prolonged midday sun exposure without skin protection."
    },
    "vasc": {
        "full_name": "Vascular Skin Lesion",
        "severity": "Low Risk - Monitor",
        "color": "#1565C0",
        "description": "A red or purplish skin mark related to localized surface blood vessels (such as angiomas).",
        "recommendations": [
            "Consult a doctor if the spot bleeds easily or enlarges rapidly.",
            "Keep the area clean and protected from friction."
        ],
        "precautions": "Do not puncture or squeeze red vascular spots."
    },
    "df": {
        "full_name": "Dermatofibroma",
        "severity": "Low Risk - Benign Nodule",
        "color": "#2E7D32",
        "description": "A firm, harmless small skin bump that often develops after a minor insect bite or skin nick.",
        "recommendations": [
            "No treatment is usually required unless it becomes painful or irritated.",
            "Have a clinician confirm if the nodule changes in texture."
        ],
        "precautions": "Avoid repeatedly irritating the bump while shaving or scratching."
    },
    "acne": {
        "full_name": "Acne Vulgaris / Inflammatory Breakouts",
        "severity": "Mild to Moderate - Treatable",
        "color": "#EF6C00",
        "description": "Clogged skin pores caused by excess sebum (oil), dead skin cells, and mild localized inflammation.",
        "recommendations": [
            "Wash face twice daily with a gentle salicylic acid or mild foaming cleanser.",
            "Use an oil-free (non-comedogenic) moisturizer and lightweight sunscreen.",
            "Consult a dermatologist if breakouts become painful, deep, or cystic."
        ],
        "precautions": "Avoid squeezing pimples, heavy oily creams, or harsh alcohol-based toners."
    },
    "healthy": {
        "full_name": "Healthy / Clear Skin",
        "severity": "Normal - Maintain Routine",
        "color": "#2E7D32",
        "description": "No significant inflammatory breakouts or abnormal lesion patterns detected in the scanned area.",
        "recommendations": [
            "Continue daily gentle cleansing, hydration, and broad-spectrum SPF 50 sunscreen.",
            "Maintain adequate water intake and a consistent skincare routine."
        ],
        "precautions": "Avoid introducing multiple strong chemical exfoliants at the same time."
    }
}

@app.get("/health")
async def health_check():
    return {"status": "online", "message": "DermaAI Dual-Engine Server Active"}

@app.post("/analyze")
async def analyze_skin(file: UploadFile = File(...), mode: str = Form(...)):
    try:
        if mode.lower() == "lesion":
            active_model = lesion_model
            base_classes = LESION_CLASSES
        else:
            active_model = facial_model
            base_classes = FACIAL_CLASSES

        # Model ka exact image size automatically detect karein (128x128 ya 224x224)
        expected_h = active_model.input_shape[1] or 128
        expected_w = active_model.input_shape[2] or 128

        image_bytes = await file.read()
        img = Image.open(io.BytesIO(image_bytes)).convert("RGB").resize((expected_w, expected_h))
        img_array = np.expand_dims(np.array(img, dtype=np.float32) / 255.0, axis=0)

        preds = active_model.predict(img_array)[0]

        class_list = list(base_classes)
        while len(class_list) < len(preds):
            class_list.append(f"class_{len(class_list)}")

        best_idx = int(np.argmax(preds))
        confidence = float(preds[best_idx]) * 100
        predicted_key = class_list[best_idx]

        top_k = min(3, len(preds))
        top_indices = np.argsort(preds)[::-1][:top_k]
        top_predictions = []
        for idx in top_indices:
            key = class_list[int(idx)]
            display_name = CONDITION_INFO.get(key, {}).get("full_name", key.upper())
            top_predictions.append({
                "name": display_name,
                "score": f"{float(preds[int(idx)]) * 100:.1f}%"
            })

        info = CONDITION_INFO.get(predicted_key, {
            "full_name": predicted_key.upper(),
            "severity": "Clinical Review Advised",
            "color": "#1565C0",
            "description": "Detected skin pattern requiring professional dermatologist evaluation.",
            "recommendations": ["Consult a qualified dermatologist for an in-person checkup."],
            "precautions": "Avoid self-medication without professional guidance."
        })

        return {
            "prediction": info["full_name"],
            "confidence": f"{confidence:.1f}%",
            "severity": info["severity"],
            "severity_color": info["color"],
            "description": info["description"],
            "recommendations": info["recommendations"],
            "precautions": info["precautions"],
            "top_predictions": top_predictions
        }
    except Exception as e:
        traceback.print_exc()
        raise HTTPException(status_code=500, detail=str(e))