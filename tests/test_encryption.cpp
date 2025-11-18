#include <QtTest/QtTest>
#include "qrgenerator.h"

class TestEncryption : public QObject
{
    Q_OBJECT

private slots:
    void initTestCase();
    void cleanupTestCase();

    void testEncryptDecrypt_data();
    void testEncryptDecrypt();
    void testEmptyPassword();
    void testUnicodePassword();
    void testLongPassword();
    void testSaltUniqueness();

private:
    QRGenerator* m_generator;
};

void TestEncryption::initTestCase()
{
    m_generator = new QRGenerator();
}

void TestEncryption::cleanupTestCase()
{
    delete m_generator;
}

void TestEncryption::testEncryptDecrypt_data()
{
    QTest::addColumn<QString>("password");

    QTest::newRow("simple") << "password123";
    QTest::newRow("special chars") << "p@ssw0rd!#$%";
    QTest::newRow("numbers") << "1234567890";
    QTest::newRow("mixed case") << "MyP@ssW0rd";
    QTest::newRow("spaces") << "my password 123";
}

void TestEncryption::testEncryptDecrypt()
{
    QFETCH(QString, password);

    // Zaszyfruj hasło - używamy refleksji przez QMetaObject
    QString encrypted;
    QMetaObject::invokeMethod(m_generator, "encryptPassword",
                             Qt::DirectConnection,
                             Q_RETURN_ARG(QString, encrypted),
                             Q_ARG(QString, password));

    QVERIFY2(!encrypted.isEmpty(), "Encrypted password should not be empty");

    // Odszyfruj hasło
    QString decrypted;
    QMetaObject::invokeMethod(m_generator, "decryptPassword",
                             Qt::DirectConnection,
                             Q_RETURN_ARG(QString, decrypted),
                             Q_ARG(QString, encrypted));

    QCOMPARE(decrypted, password);
}

void TestEncryption::testEmptyPassword()
{
    QString encrypted;
    QMetaObject::invokeMethod(m_generator, "encryptPassword",
                             Qt::DirectConnection,
                             Q_RETURN_ARG(QString, encrypted),
                             Q_ARG(QString, QString()));

    QVERIFY2(encrypted.isEmpty(), "Empty password should return empty encrypted string");
}

void TestEncryption::testUnicodePassword()
{
    QString password = "Zażółć gęślą jaźń 日本語";

    QString encrypted;
    QMetaObject::invokeMethod(m_generator, "encryptPassword",
                             Qt::DirectConnection,
                             Q_RETURN_ARG(QString, encrypted),
                             Q_ARG(QString, password));

    QString decrypted;
    QMetaObject::invokeMethod(m_generator, "decryptPassword",
                             Qt::DirectConnection,
                             Q_RETURN_ARG(QString, decrypted),
                             Q_ARG(QString, encrypted));

    QCOMPARE(decrypted, password);
}

void TestEncryption::testLongPassword()
{
    QString password = "ThisIsAVeryLongPasswordWithMoreThan64CharactersToTestIfEncryptionWorksCorrectlyWithLongPasswords123!@#";

    QString encrypted;
    QMetaObject::invokeMethod(m_generator, "encryptPassword",
                             Qt::DirectConnection,
                             Q_RETURN_ARG(QString, encrypted),
                             Q_ARG(QString, password));

    QString decrypted;
    QMetaObject::invokeMethod(m_generator, "decryptPassword",
                             Qt::DirectConnection,
                             Q_RETURN_ARG(QString, decrypted),
                             Q_ARG(QString, encrypted));

    QCOMPARE(decrypted, password);
}

void TestEncryption::testSaltUniqueness()
{
    QString password = "test123";

    // Zaszyfruj to samo hasło dwa razy
    QString encrypted1;
    QMetaObject::invokeMethod(m_generator, "encryptPassword",
                             Qt::DirectConnection,
                             Q_RETURN_ARG(QString, encrypted1),
                             Q_ARG(QString, password));

    QString encrypted2;
    QMetaObject::invokeMethod(m_generator, "encryptPassword",
                             Qt::DirectConnection,
                             Q_RETURN_ARG(QString, encrypted2),
                             Q_ARG(QString, password));

    // Zaszyfrowane hasła powinny się różnić (losowy salt)
    QVERIFY2(encrypted1 != encrypted2,
             "Encrypted passwords should be different due to random salt");

    // Ale oba powinny deszyfrować się do tego samego
    QString decrypted1;
    QMetaObject::invokeMethod(m_generator, "decryptPassword",
                             Qt::DirectConnection,
                             Q_RETURN_ARG(QString, decrypted1),
                             Q_ARG(QString, encrypted1));

    QString decrypted2;
    QMetaObject::invokeMethod(m_generator, "decryptPassword",
                             Qt::DirectConnection,
                             Q_RETURN_ARG(QString, decrypted2),
                             Q_ARG(QString, encrypted2));

    QCOMPARE(decrypted1, password);
    QCOMPARE(decrypted2, password);
}

QTEST_MAIN(TestEncryption)
#include "test_encryption.moc"
