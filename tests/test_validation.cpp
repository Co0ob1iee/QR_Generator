#include <QtTest/QtTest>
#include "qrgenerator.h"

class TestValidation : public QObject
{
    Q_OBJECT

private slots:
    void initTestCase();
    void cleanupTestCase();

    // URL validation tests
    void testValidUrl_data();
    void testValidUrl();
    void testInvalidUrl_data();
    void testInvalidUrl();

    // Email validation tests
    void testValidEmail_data();
    void testValidEmail();
    void testInvalidEmail_data();
    void testInvalidEmail();

    // Phone validation tests
    void testValidPhone_data();
    void testValidPhone();
    void testInvalidPhone_data();
    void testInvalidPhone();

private:
    QRGenerator* m_generator;
};

void TestValidation::initTestCase()
{
    m_generator = new QRGenerator();
}

void TestValidation::cleanupTestCase()
{
    delete m_generator;
}

// URL Tests
void TestValidation::testValidUrl_data()
{
    QTest::addColumn<QString>("url");

    QTest::newRow("simple https") << "https://example.com";
    QTest::newRow("simple http") << "http://example.com";
    QTest::newRow("with path") << "https://example.com/path/to/page";
    QTest::newRow("with query") << "https://example.com?param=value";
    QTest::newRow("with port") << "https://example.com:8080";
    QTest::newRow("with fragment") << "https://example.com#section";
    QTest::newRow("ip address") << "http://192.168.1.1";
    QTest::newRow("subdomain") << "https://sub.example.com";
    QTest::newRow("without protocol") << "example.com";
}

void TestValidation::testValidUrl()
{
    QFETCH(QString, url);

    // URLs without protocol should have it added first
    QString testUrl = url;
    if (!testUrl.startsWith("http://") && !testUrl.startsWith("https://")) {
        testUrl = "https://" + testUrl;
    }

    QVERIFY2(m_generator->isValidUrl(testUrl),
             qPrintable(QString("URL should be valid: %1").arg(testUrl)));
}

void TestValidation::testInvalidUrl_data()
{
    QTest::addColumn<QString>("url");

    QTest::newRow("empty") << "";
    QTest::newRow("spaces") << "https://example .com";
    QTest::newRow("invalid chars") << "https://exam ple@#$.com";
    QTest::newRow("no domain") << "https://";
    QTest::newRow("just text") << "not a url";
}

void TestValidation::testInvalidUrl()
{
    QFETCH(QString, url);
    QVERIFY2(!m_generator->isValidUrl(url),
             qPrintable(QString("URL should be invalid: %1").arg(url)));
}

// Email Tests
void TestValidation::testValidEmail_data()
{
    QTest::addColumn<QString>("email");

    QTest::newRow("simple") << "user@example.com";
    QTest::newRow("with dots") << "user.name@example.com";
    QTest::newRow("with plus") << "user+tag@example.com";
    QTest::newRow("with numbers") << "user123@example.com";
    QTest::newRow("subdomain") << "user@mail.example.com";
    QTest::newRow("empty (optional)") << "";
}

void TestValidation::testValidEmail()
{
    QFETCH(QString, email);
    QVERIFY2(m_generator->isValidEmail(email),
             qPrintable(QString("Email should be valid: %1").arg(email)));
}

void TestValidation::testInvalidEmail_data()
{
    QTest::addColumn<QString>("email");

    QTest::newRow("no @") << "userexample.com";
    QTest::newRow("no domain") << "user@";
    QTest::newRow("no user") << "@example.com";
    QTest::newRow("double @") << "user@@example.com";
    QTest::newRow("spaces") << "user @example.com";
    QTest::newRow("no tld") << "user@example";
}

void TestValidation::testInvalidEmail()
{
    QFETCH(QString, email);
    QVERIFY2(!m_generator->isValidEmail(email),
             qPrintable(QString("Email should be invalid: %1").arg(email)));
}

// Phone Tests
void TestValidation::testValidPhone_data()
{
    QTest::addColumn<QString>("phone");

    QTest::newRow("international") << "+48123456789";
    QTest::newRow("with spaces") << "+48 123 456 789";
    QTest::newRow("with dashes") << "+48-123-456-789";
    QTest::newRow("with dots") << "+48.123.456.789";
    QTest::newRow("with parentheses") << "(48) 123-456-789";
    QTest::newRow("simple") << "123456789";
    QTest::newRow("empty (optional)") << "";
}

void TestValidation::testValidPhone()
{
    QFETCH(QString, phone);
    QVERIFY2(m_generator->isValidPhone(phone),
             qPrintable(QString("Phone should be valid: %1").arg(phone)));
}

void TestValidation::testInvalidPhone_data()
{
    QTest::addColumn<QString>("phone");

    QTest::newRow("letters") << "abc123def";
    QTest::newRow("too short") << "123";
    QTest::newRow("special chars") << "123@456#789";
}

void TestValidation::testInvalidPhone()
{
    QFETCH(QString, phone);
    QVERIFY2(!m_generator->isValidPhone(phone),
             qPrintable(QString("Phone should be invalid: %1").arg(phone)));
}

QTEST_MAIN(TestValidation)
#include "test_validation.moc"
