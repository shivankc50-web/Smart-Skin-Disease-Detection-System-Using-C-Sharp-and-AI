# DermaAI — Dual-Engine AI Skin Disease Detection System

A wireless mobile-to-server deep learning prototype built for preliminary skin condition screening. The application combines a modern **C# (.NET MAUI)** Android client with a **Python FastAPI** backend hosting two specialized **TensorFlow/Keras CNN** models, complete with clinical recommendations, risk severity indicators, differential probabilities, and session scan tracking.

**Project ID:** PC#N-V-2026-T007  
**Team (#NOVICES):** Shivank Chauhan (Team Lead), Anshu Kamboj, Priya Purohit, Achal

---

## Key Features

- **Dual-Engine AI Architecture:**
  - **Clinical Lesion Classifier (`skin_disease_model.h5`):** Trained on the Kaggle HAM10000 dataset to classify 7 clinical skin lesion categories (`akiec`, `bcc`, `bkl`, `df`, `mel`, `nv`, `vasc`).
  - **Facial Skin Analyzer (`facial_skin_model.h5`):** Trained on open-source facial skin data to screen routine facial skin concerns (such as acne vs. healthy skin).
- **Live Server Status Indicator:** Real-time `/health` endpoint ping showing **Server Online** / **Offline** connection status over local Wi-Fi.
- **Comprehensive AI Screening Report:**
  - Color-coded **Risk / Severity Badge** (`Low Risk`, `Moderate`, `High Priority`).
  - **Top-3 Differential Probabilities** breakdown across candidate classes.
  - **Actionable Care Recommendations** and **Important Precautions**.
  - **Clinical ABCDE Self-Check Guide** for pigmented lesions.
- **Practical Utility Tools:** One-tap **Share Report** summary export, **Find Nearby Dermatologist** map search, and **Recent Session Scans** history.

---

## App Screenshots

| Home & Engine Selection | AI Diagnostic Report & Care Guide |
| :---: | :---: |
| ![Home Screen](screenshots/home_screen.png) | ![Report Screen](screenshots/report_screen.png) |

---

## Repository Structure

```text
├── backend/                     # Python FastAPI server & trained .h5 CNN models
│   ├── main.py                  # Dual-engine inference API & medical knowledge mapping
│   ├── skin_disease_model.h5    # Trained Clinical Lesion CNN model
│   ├── facial_skin_model.h5     # Trained Facial Skin CNN model
│   └── requirements.txt         # Python package dependencies
├── frontend/                    # C# .NET MAUI Android application source code
├── screenshots/                 # Application UI & screening output screenshots
└── README.md                    # Complete project overview and setup instructions
```

---

## Technology Stack

- **Mobile Frontend:** C#, .NET MAUI (Android), `MediaPicker`, `HttpClient`
- **Backend API Server:** Python, FastAPI, Uvicorn
- **Deep Learning & Image Processing:** TensorFlow, Keras, NumPy, Pillow (PIL)
- **Datasets:** Kaggle HAM10000 & Open-Source Facial Skin Dataset

---

## How to Run the Project

### 1. Start the Backend Server (Laptop / PC)

1. Open Command Prompt inside the `backend` folder:
   ```bash
   cd backend
   ```
2. Install all required Python libraries:
   ```bash
   pip install -r requirements.txt
   ```
3. Find your laptop's local Wi-Fi IPv4 address:
   ```bash
   ipconfig
   ```
4. Launch the FastAPI server over your local network:
   ```bash
   python -m uvicorn main:app --host 0.0.0.0 --port 8000 --reload
   ```

### 2. Run the Mobile App (Visual Studio 2022)

1. Open `SkinDiseaseApp.slnx` inside the `frontend` folder using **Visual Studio 2022**.
2. In `MainPage.xaml.cs`, update `SERVER_BASE_URL` with your laptop's IPv4 address:
   ```csharp
   private const string SERVER_BASE_URL = "http://<YOUR_LAPTOP_IPV4>:8000";
   ```
3. Connect both your laptop and Android smartphone to the **same Wi-Fi hotspot**.
4. Build and deploy the app to your Android device, verify the green **Server Online** badge, choose an engine (**Clinical Lesion** or **Facial Skin**), capture or select an image, and tap **Analyze Skin Condition**.

---

## Disclaimer

This project is an academic working prototype developed for educational and preliminary screening demonstration purposes only. It is not a certified medical diagnostic tool and does not replace professional dermatological evaluation.
