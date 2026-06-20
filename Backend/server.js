const express = require('express');
const cors = require('cors');
const sql = require('mssql');
require('dotenv').config();

const app = express();
app.use(cors());
app.use(express.json());
app.use(express.urlencoded({ extended: true }));

const config = {
    server: process.env.DB_SERVER || 'localhost',
    database: process.env.DB_NAME || 'VR_GameDB',
    user: process.env.DB_USER || 'sa',
    password: process.env.DB_PASSWORD || '123456',
    options: { trustServerCertificate: true }
};

// POST /api/auth/register
app.post('/api/auth/register', async (req, res) => {
    const { username, password, name } = req.body;
    if (!username || !password) {
        return res.status(400).json({ error: 'Thiếu thông tin' });
    }
    if (password.length < 8 || !/[A-Z]/.test(password) || !/[!@#$%^&*(),.?":{}|<>]/.test(password)) {
        return res.status(400).json({ error: 'Mật khẩu phải có tối thiểu 8 ký tự, ít nhất 1 ký tự Hoa và 1 ký tự đặc biệt (theo VR_QD_02)' });
    }

    try {
        await sql.connect(config);

        // Check username exists
        const check = await sql.query`SELECT * FROM User_Account WHERE User_Username = ${username}`;
        if (check.recordset.length > 0) {
            return res.status(409).json({ error: 'Tên đăng nhập đã tồn tại' });
        }

        // Create User + Account
        const userId = 'USR_' + Date.now();
        const hash = Buffer.from(password).toString('base64'); // Đơn giản, nên dùng bcrypt

        await sql.query`
            INSERT INTO Users (User_Id, User_Name) VALUES (${userId}, ${name || username})
        `;
        await sql.query`
            INSERT INTO User_Account (Account_Id, User_Id, User_Username, User_Password)
            VALUES (${'ACC_' + Date.now()}, ${userId}, ${username}, ${hash})
        `;

        res.json({ success: true, userId, username });
    } catch (err) {
        console.error(err);
        res.status(500).json({ error: 'Lỗi server: ' + err.message });
    }
});

// POST /api/auth/login
app.post('/api/auth/login', async (req, res) => {
    const { username, password } = req.body;
    try {
        await sql.connect(config);
        const hash = Buffer.from(password).toString('base64');
        const result = await sql.query`
            SELECT ua.Account_Id, ua.User_Id, u.User_Name
            FROM User_Account ua
            JOIN Users u ON u.User_Id = ua.User_Id
            WHERE ua.User_Username = ${username} AND ua.User_Password = ${hash}
        `;

        if (result.recordset.length === 0) {
            return res.status(401).json({ error: 'Tên đăng nhập hoặc mật khẩu không đúng' });
        }

        const user = result.recordset[0];
        // Tạo session login
        const loginId = 'LOG_' + Date.now();
        await sql.query`
            INSERT INTO Login_Session (Login_Id, User_Id, Session_Join_Time)
            VALUES (${loginId}, ${user.User_Id}, GETDATE())
        `;

        res.json({ success: true, userId: user.User_Id, username, loginId });
    } catch (err) {
        console.error(err);
        res.status(500).json({ error: 'Lỗi server: ' + err.message });
    }
});


app.put('/api/auth/logout', async (req, res) => {
    const { loginId, sessionLeftTime } = req.body;

    if (!loginId || !sessionLeftTime) {
        return res.status(400).json({ error: 'Thiếu thông tin phiên đăng nhập để cập nhật logout!' });
    }

    try {
        await sql.connect(config);

        // Cập nhật mốc thời gian thoát vào bảng Login_Session khớp với Login_Id
        await sql.query`
            UPDATE Login_Session 
            SET Session_Left_Time = ${sessionLeftTime} 
            WHERE Login_Id = ${loginId}
        `;

        console.log(`[SQL SUCCESS] Người chơi đã tắt game! Cập nhật Session_Left_Time thành công cho phiên: ${loginId}`);
        res.json({ success: true, message: 'Cập nhật Session_Left_Time thành công!' });
    } catch (err) {
        console.error("Lỗi cập nhật Session Left Time:", err);
        res.status(500).json({ error: 'Lỗi cập nhật SQL: ' + err.message });
    }
});


//API GHI NHẬN LỊCH SỬ THAM QUAN VR

// 1. API POST: Ghi nhận thời điểm vào khu vực
app.post('/api/activitylog', async (req, res) => {
    const { Log_Id, Login_Id, Location_Id, Enter_Time } = req.body;
    
    if (!Log_Id || !Location_Id || !Enter_Time) {
        return res.status(400).json({ error: 'Thiếu thông tin Log định danh!' });
    }

    try {
        await sql.connect(config);
        
        // Thêm bản ghi mới vào bảng Activity_Log
        await sql.query`
            INSERT INTO Activity_Log (Log_Id, Login_Id, Location_Id, Enter_Time, Leave_Time)
            VALUES (${Log_Id}, ${Login_Id || null}, ${Location_Id}, ${Enter_Time}, NULL)
        `;
        
        console.log(`[SQL SUCCESS] Đã tạo log vào vùng: ${Location_Id} cho phiên ${Login_Id}`);
        res.json({ success: true, message: 'Ghi nhận Enter_Time thành công!' });
    } catch (err) {
        console.error("Lỗi POST Activity Log:", err);
        res.status(500).json({ error: 'Lỗi nạp log SQL: ' + err.message });
    }
});

// 2. API PUT: Cập nhật thời điểm rời khu vực
app.put('/api/activitylog/:id', async (req, res) => {
    const logIdFromUrl = req.params.id;
    const { Leave_Time } = req.body;

    if (!Leave_Time) {
        return res.status(400).json({ error: 'Thiếu thông tin Leave_Time!' });
    }

    try {
        await sql.connect(config);

        // Cập nhật Leave_Time vào đúng bản ghi có Log_Id tương ứng
        const result = await sql.query`
            UPDATE Activity_Log 
            SET Leave_Time = ${Leave_Time} 
            WHERE Log_Id = ${logIdFromUrl}
        `;

        console.log(`[SQL SUCCESS] Đã cập nhật log rời vùng cho bản ghi: ${logIdFromUrl}`);
        res.json({ success: true, message: 'Ghi nhận Leave_Time thành công!' });
    } catch (err) {
        console.error("Lỗi PUT Activity Log:", err);
        res.status(500).json({ error: 'Lỗi cập nhật SQL: ' + err.message });
    }
});





app.listen(3000, () => console.log('VR Backend running on port 3000'));