# Tự deploy backend bằng GitHub Actions — cài đặt 1 lần

Bản 05/11/2026. Workflow: `.github/workflows/deploy-backend.yml`.

## Sau khi cài xong thì chạy thế nào

| Bạn push lên `main`… | Chuyện gì xảy ra |
|---|---|
| Chỉ sửa frontend | Cloudflare tự build như trước. GitHub Actions không chạy |
| Có sửa `backend/**` | Actions chạy toàn bộ test backend (~860 test, Postgres thật). PASS ⇒ `gcloud run deploy vitale-api`. FAIL ⇒ không deploy, web giữ bản cũ |

Khi deploy, Actions làm đúng như bước 2.4 của `HUONG-DAN-DEPLOY-V4.md`:
1. Deploy kèm `RUN_MIGRATIONS_ON_STARTUP=true` ⇒ bản mới tự áp migration mới (không có thì không làm gì).
2. Gỡ cờ đó (bản chạy tiếp chỉ kiểm tra schema).
3. Gọi `https://vitale.com.vn/api/v1/health` ⇒ phải `healthy`.

Mỗi lần mất khoảng 15–20 phút (test ~6 phút, Google build image ~8 phút). Repo private ⇒ tốn phút Actions miễn phí (2.000 phút/tháng, workflow đo sức khoẻ cũng dùng chung).

**Bảo mật**: GitHub không giữ key Google nào. GitHub xin một token ngắn hạn, Google chỉ chấp nhận token của **đúng repo `AllainDev/ViTale`, nhánh `main`**. Tài khoản deploy chỉ có quyền deploy Cloud Run, không đọc được bí mật hay database.

---

## Bước 1 — 🧑 Tạo tài khoản deploy trên Google Cloud (~10 phút)

Không cần cài gì: mở **console.cloud.google.com**, chọn project `vitale-prod-510701`, bấm biểu tượng **Cloud Shell** (`>_`, góc trên phải). Dán **từng khối** dưới đây, Enter.

Các lệnh không chứa bí mật.

**1a. Biến dùng chung** (mở Cloud Shell mới thì dán lại khối này):
```bash
PROJECT_ID=vitale-prod-510701
REPO=AllainDev/ViTale
gcloud config set project $PROJECT_ID
PROJECT_NUMBER=$(gcloud projects describe $PROJECT_ID --format='value(projectNumber)')
SA=github-deploy@$PROJECT_ID.iam.gserviceaccount.com
RUNTIME_SA=$(gcloud run services describe vitale-api --region asia-southeast1 --format='value(spec.template.spec.serviceAccountName)')
[ -z "$RUNTIME_SA" ] && RUNTIME_SA=$PROJECT_NUMBER-compute@developer.gserviceaccount.com
echo "project=$PROJECT_NUMBER runtime=$RUNTIME_SA"
```
✅ In ra 1 dãy số và 1 địa chỉ `...@...gserviceaccount.com`.

**1b. Tài khoản deploy + quyền** (đúng bộ quyền Google ghi cho "deploy từ mã nguồn"):
```bash
gcloud services enable iamcredentials.googleapis.com sts.googleapis.com
gcloud iam service-accounts create github-deploy --display-name="GitHub Actions deploy vitale-api"
sleep 10   # tài khoản mới cần vài giây mới gán quyền được
gcloud projects add-iam-policy-binding $PROJECT_ID --member="serviceAccount:$SA" --role=roles/run.sourceDeveloper --condition=None
gcloud projects add-iam-policy-binding $PROJECT_ID --member="serviceAccount:$SA" --role=roles/serviceusage.serviceUsageConsumer --condition=None
gcloud iam service-accounts add-iam-policy-binding $RUNTIME_SA --member="serviceAccount:$SA" --role=roles/iam.serviceAccountUser
```

**1c. Cho GitHub (chỉ repo này, chỉ nhánh `main`) dùng tài khoản trên:**
```bash
gcloud iam workload-identity-pools create github --location=global --display-name="GitHub Actions"
gcloud iam workload-identity-pools providers create-oidc vitale-main --location=global --workload-identity-pool=github \
  --display-name="AllainDev/ViTale main" \
  --issuer-uri="https://token.actions.githubusercontent.com" \
  --attribute-mapping="google.subject=assertion.sub,attribute.repository=assertion.repository,attribute.ref=assertion.ref" \
  --attribute-condition="assertion.repository=='$REPO' && assertion.ref=='refs/heads/main'"
gcloud iam service-accounts add-iam-policy-binding $SA --role=roles/iam.workloadIdentityUser \
  --member="principalSet://iam.googleapis.com/projects/$PROJECT_NUMBER/locations/global/workloadIdentityPools/github/attribute.repository/$REPO"
```

**1d. In 2 giá trị cho bước 2:**
```bash
echo "GCP_WIF_PROVIDER = projects/$PROJECT_NUMBER/locations/global/workloadIdentityPools/github/providers/vitale-main"
echo "GCP_DEPLOY_SA    = $SA"
```
Hai giá trị này **không phải bí mật** (chỉ là địa chỉ), gửi tôi kiểm cũng được.

Lệnh nào báo lỗi: chép dòng lỗi gửi tôi. Báo `already exists` thì bỏ qua, chạy lệnh sau.

## Bước 2 — 🧑 Đặt 2 biến trên GitHub (~2 phút)

**github.com/AllainDev/ViTale** → **Settings** → **Secrets and variables** → **Actions** → tab **Variables** (không phải Secrets) → **New repository variable**, 2 lần:
- Name `GCP_WIF_PROVIDER`, Value = dòng đầu ở 1d (phần sau dấu `=`).
- Name `GCP_DEPLOY_SA`, Value = dòng thứ hai.

✅ Tab Variables có đủ 2 dòng.

## Bước 3 — Chạy thử lần đầu

1. 🤖 Nhắn «push workflow». Tôi push file workflow ⇒ Actions tự chạy (file workflow nằm trong danh sách kích hoạt).
   Nếu bước 2 chưa xong: chỉ chạy test, job deploy hiện **skipped** — bình thường. Làm xong bước 2 thì vào **Actions** → **deploy-backend** → **Run workflow** → `main`.
2. 🧑 **Actions** → lần chạy mới nhất. ✅ 2 job `test` và `deploy` xanh.
3. ✅ Cloud Run → `vitale-api` → **Revisions**: bản mới nhất có label `commit=<7 ký tự>` trùng commit trên GitHub.

Đỏ ở job `deploy`, bước `google-github-actions/auth` hoặc `gcloud run deploy`: mở bước đó, chép ~30 dòng cuối gửi tôi (log không chứa bí mật). Hay gặp:
- `Permission 'iam.serviceAccounts.getAccessToken' denied` ⇒ khối 1c chưa chạy đủ, hoặc tên repo / nhánh khác.
- `PERMISSION_DENIED ... run.services...` ⇒ khối 1b thiếu quyền.

---

## Từ giờ trở đi

- **Đừng deploy backend tay** từ máy cá nhân nữa: deploy tay lấy code trong thư mục máy đó, có thể đè mất bản trên `main`. Cần gấp thì chạy lại workflow: **Actions** → **deploy-backend** → **Run workflow**.
- **Biến môi trường / bí mật** trên Cloud Run vẫn đặt tay như cũ (`gcloud run services update ... --update-env-vars`). Workflow chỉ đụng `RUN_MIGRATIONS_ON_STARTUP` và label `commit`, không xoá biến nào.
- **Quay về bản trước**: Cloud Run → `vitale-api` → **Revisions** → **Manage traffic** → 100% cho bản trước. Khoảng 1 phút, không build lại. Lần push sau lại deploy bản mới.
- **Test đỏ** ⇒ không có gì lên production. Sửa code, push lại.

## Nên kiểm thêm: Groq dự phòng ở production

MiniMax hết quota ⇒ chat chuyển sang Groq **chỉ khi** Cloud Run có biến `GROQ_API_KEYS`. Kiểm: Cloud Run → `vitale-api` → tab **Revisions** → bấm bản đang nhận 100% traffic → khung bên phải, tab **Variables & Secrets**: có dòng `GROQ_API_KEYS` không (chỉ xem tên, không cần bấm deploy gì). Không có thì bạn tự đặt (có bí mật):
```bash
gcloud run services update vitale-api --region asia-southeast1 --update-env-vars GROQ_API_KEYS=<key Groq>
```
